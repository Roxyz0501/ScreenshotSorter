using System.Buffers;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ScreenshotSorter;

internal sealed record MoveResult(string Status, string File, string? Target = null);

internal static class SafeMover
{
    // The open handle prevents another process replacing/writing the source while it is moved.
    // Same-volume rename is metadata-only; cross-volume deletion addresses this exact handle.
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint mode, uint flags, nint template);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int kind, nint data, uint length);

    private static int Rename(SafeFileHandle handle, string destination)
    {
        var name = System.Text.Encoding.Unicode.GetBytes(destination);
        // Win32 path normalization also requires a trailing UTF-16 NUL.
        var size = 20 + name.Length + 2;
        var memory = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.Copy(new byte[size], 0, memory, size);
            Marshal.WriteInt32(memory, 16, name.Length);
            Marshal.Copy(name, 0, memory + 20, name.Length);
            return SetFileInformationByHandle(handle, 3, memory, (uint)size) ? 0 : Marshal.GetLastWin32Error();
        }
        finally { Marshal.FreeHGlobal(memory); }
    }
    private static bool DeleteOpenedFile(SafeFileHandle handle)
    {
        var memory = Marshal.AllocHGlobal(4);
        try { Marshal.WriteInt32(memory, 1); return SetFileInformationByHandle(handle, 4, memory, 4); }
        finally { Marshal.FreeHGlobal(memory); }
    }
    private static string UniqueTarget(string directory, string name, int attempt) => Path.Combine(directory,
        attempt == 0 ? name : $"{Path.GetFileNameWithoutExtension(name)}_{Guid.NewGuid():N}{Path.GetExtension(name)}");

    public static MoveResult Move(MoveRequest request, CancellationToken cancel = default, bool forceCopy = false, Action<string>? fault = null)
    {
        var source = Path.GetFullPath(request.Source);
        var destination = Paths.NormalizeDestination(request.Destination);
        if (!Paths.IsLocalAbsolute(source) || !Paths.IsScreenshot(source) || Paths.InDirectory(source, destination))
            throw new ArgumentException("Invalid screenshot or identical folders.");
        cancel.ThrowIfCancellationRequested();
        using var handle = CreateFileW(source, 0x80010000, 0, 0, 3, 0x08000000, 0);
        if (handle.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
        var info = new FileInfo(source);
        var length = RandomAccess.GetLength(handle);
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 || length == 0 ||
            info.LastWriteTimeUtc < request.StartedUtc.AddSeconds(-2) || info.LastWriteTimeUtc > DateTime.UtcNow.AddSeconds(2))
            throw new IOException("Source is not the newly completed screenshot.");
        var folder = new DirectoryInfo(destination);
        if (!folder.Exists) { folder.Create(); folder.Refresh(); }
        // A linked destination could resolve back to the source directory. Do not route into it.
        for (var d = folder; d is not null; d = d.Parent)
            if ((d.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Linked destinations are unsupported.");
        var file = Path.GetFileName(source);
        for (var attempt = 0; attempt < 3 && !forceCopy; attempt++)
        {
            var target = UniqueTarget(destination, file, attempt);
            var error = Rename(handle, target);
            if (error == 0) return new("Moved", file, target);
            if (error == 17) break; // ERROR_NOT_SAME_DEVICE
            if (error is 80 or 183) continue;
            throw new Win32Exception(error);
        }
        var temp = Path.Combine(destination, ".screenshotsorter-" + Guid.NewGuid().ToString("N") + ".tmp");
        var ownsTemp = false;
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 1))
            {
                ownsTemp = true;
                const int chunk = 128 * 1024;
                var buffer = ArrayPool<byte>.Shared.Rent(chunk);
                try
                {
                    long copied = 0;
                    while (copied < length)
                    {
                        cancel.ThrowIfCancellationRequested();
                        var read = RandomAccess.Read(handle, buffer.AsSpan(0, (int)Math.Min(chunk, length - copied)), copied);
                        if (read == 0) throw new IOException("Unexpected end of screenshot.");
                        output.Write(buffer, 0, read);
                        copied += read;
                    }
                }
                finally { ArrayPool<byte>.Shared.Return(buffer, clearArray: true); }
                output.Flush(true);
                if (output.Length != length || RandomAccess.GetLength(handle) != length) throw new IOException("Incomplete copy.");
            }
            fault?.Invoke("copied");
            File.SetLastWriteTimeUtc(temp, info.LastWriteTimeUtc);
            cancel.ThrowIfCancellationRequested();
            string? target = null;
            for (var attempt = 0; attempt < 3; attempt++)
            {
                var candidate = UniqueTarget(destination, file, attempt);
                try { File.Move(temp, candidate, false); ownsTemp = false; target = candidate; break; }
                catch (IOException) when (File.Exists(candidate)) { }
            }
            if (target is null) throw new IOException("Unable to choose an unused destination filename.");
            // After commit, never retry the copy if source deletion fails. Both files are kept.
            try { fault?.Invoke("committed"); return new(DeleteOpenedFile(handle) ? "Moved" : "CopiedOriginalKept", file, target); }
            catch { return new("CopiedOriginalKept", file, target); }
        }
        finally { try { if (ownsTemp) File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }
}
