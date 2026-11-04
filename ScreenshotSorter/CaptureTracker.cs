namespace ScreenshotSorter;

internal sealed record Capture(bool Move, string Destination, string Directory, string PreviousPath, DateTime StartedUtc);
internal sealed record MoveRequest(string Source, string Destination, DateTime StartedUtc);

// State comes from the scheduling detour, never from a delayed filesystem notification.
internal sealed class CaptureTracker
{
    public Capture? Pending { get; private set; }
    public static bool ShouldMove(bool enabled, bool gpose, bool hidden) => enabled && !gpose && !hidden;
    public void Accept(Capture capture) => Pending = capture;
    public void Clear() => Pending = null;
    public MoveRequest? Complete(bool requested, bool callbackPending, bool success, string path, DateTime now)
    {
        var p = Pending;
        if (p is null) return null;
        if (now - p.StartedUtc > TimeSpan.FromSeconds(30) || now < p.StartedUtc) { Clear(); return null; }
        if (requested || callbackPending) return null;
        Clear();
        if (!success || !p.Move || string.Equals(path, p.PreviousPath, StringComparison.OrdinalIgnoreCase)) return null;
        if (!Paths.IsLocalAbsolute(path) || !Paths.IsLocalAbsolute(p.Directory)) return null;
        if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(p.Directory)), StringComparison.OrdinalIgnoreCase)) return null;
        if (!Paths.IsScreenshot(path)) return null;
        return new(path, p.Destination, p.StartedUtc);
    }
}

internal static class Paths
{
    public static bool IsLocalAbsolute(string path) => path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && (path[2] is '\\' or '/') && !path[2..].Contains(':') && path.IndexOfAny(['\0','*','?','"','<','>','|']) < 0;
    public static bool IsScreenshot(string path) => Path.GetFileName(path).StartsWith("ffxiv_", StringComparison.OrdinalIgnoreCase) && Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".bmp";
    public static string NormalizeDestination(string path)
    {
        path = path.Trim();
        if (!IsLocalAbsolute(path)) throw new ArgumentException("A local absolute folder path is required.");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }
    public static bool SameDirectory(string source, string destination) => string.Equals(Path.GetDirectoryName(Path.GetFullPath(source)), NormalizeDestination(destination), StringComparison.OrdinalIgnoreCase);
}
