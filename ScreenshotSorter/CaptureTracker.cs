namespace ScreenshotSorter;

internal sealed record Capture(bool Move, string Destination, string Directory, string PreviousPath, DateTime StartedUtc);
internal sealed record MoveRequest(string Source, string Destination, DateTime StartedUtc);

// State comes from the scheduling detour, never from a delayed filesystem notification.
internal sealed class CaptureTracker
{
    // Only the empty fast path reads outside the observer lock.
    private volatile Capture? pending;
    public Capture? Pending => pending;
    public static bool ShouldMove(bool enabled, bool gpose, bool hidden) => enabled && !gpose && !hidden;
    public void Accept(Capture capture) => pending = capture;
    public void Clear() => pending = null;
    public bool DiscardIfSuperseded(bool accepted)
    {
        // The native slot carries only one result. A second accepted request
        // makes it unsafe to apply the first capture's UI state to that slot.
        if (!accepted || Pending is null) return false;
        Clear();
        return true;
    }
    public MoveRequest? Complete(bool requested, bool callbackPending, bool success, string path, DateTime now)
    {
        var p = Pending;
        if (p is null) return null;
        if (now - p.StartedUtc > TimeSpan.FromSeconds(30) || now < p.StartedUtc) { Clear(); return null; }
        if (requested || callbackPending) return null;
        Clear();
        if (!success || !p.Move || string.Equals(path, p.PreviousPath, StringComparison.OrdinalIgnoreCase)) return null;
        if (!Paths.IsLocalAbsolute(path) || !Paths.IsLocalAbsolute(p.Directory)) return null;
        if (!Paths.InDirectory(Path.GetFullPath(path), Path.GetFullPath(p.Directory))) return null;
        if (!Paths.IsScreenshot(path)) return null;
        return new(path, p.Destination, p.StartedUtc);
    }
}

internal static class Paths
{
    private static readonly System.Buffers.SearchValues<char> Invalid = System.Buffers.SearchValues.Create("\0*?\"<>|:");
    public static bool IsLocalAbsolute(string path) => path.Length >= 3 && char.IsAsciiLetter(path[0]) &&
        path[1] == ':' && (path[2] is '\\' or '/') && !path.AsSpan(3).ContainsAny(Invalid);
    public static bool IsScreenshot(string path)
    {
        var file = Path.GetFileName(path.AsSpan());
        if (!file.StartsWith("ffxiv_", StringComparison.OrdinalIgnoreCase)) return false;
        var ext = Path.GetExtension(file);
        return ext.Equals(".png", StringComparison.OrdinalIgnoreCase) || ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) || ext.Equals(".bmp", StringComparison.OrdinalIgnoreCase);
    }
    public static string NormalizeDestination(string path)
    {
        path = path.Trim();
        if (!IsLocalAbsolute(path)) throw new ArgumentException("A local absolute folder path is required.");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }
    public static bool InDirectory(string fullPath, string fullDirectory) =>
        Path.GetDirectoryName(fullPath.AsSpan()).Equals(Path.TrimEndingDirectorySeparator(fullDirectory.AsSpan()), StringComparison.OrdinalIgnoreCase);
}
