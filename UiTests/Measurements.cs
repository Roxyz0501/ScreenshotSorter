using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ScreenshotSorter;

// Optional Windows microbenchmarks. Run only in the synthetic UI host with sorting disabled.
internal static class Measurements
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Io
    {
        public ulong Reads, Writes, Other, ReadBytes, WriteBytes, OtherBytes;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetProcessIoCounters(nint process, out Io counters);

    private static Io Counters() => GetProcessIoCounters(-1, out var value)
        ? value : throw new InvalidOperationException("No IO counters");

    public static void Run(Plugin plugin, string output)
    {
        const BindingFlags fields = BindingFlags.NonPublic | BindingFlags.Instance;
        // Bind only the two fields used by an empty poll. Do not install a game hook.
        var observer = (ScreenShotObserver)RuntimeHelpers.GetUninitializedObject(typeof(ScreenShotObserver));
        var observerField = typeof(Plugin).GetField("observer", fields)!;
        if (observerField.GetValue(plugin) != null) throw new InvalidOperationException("Expected disabled fixture");
        typeof(ScreenShotObserver).GetField("gate", fields)!.SetValue(observer, new object());
        typeof(ScreenShotObserver).GetField("tracker", fields)!.SetValue(observer, new CaptureTracker());
        var update = typeof(Plugin).GetMethod("Update", fields)!.CreateDelegate<Action<Dalamud.Plugin.Services.IFramework>>(plugin);
        observerField.SetValue(plugin, observer);
        try
        {
            Measure("idle update", 1_000_000, () => update(null!));
        }
        finally { observerField.SetValue(plugin, null); }

        var root = Directory.CreateDirectory(Path.Combine(output, Guid.NewGuid().ToString("N"))).FullName;
        var dst = Directory.CreateDirectory(Path.Combine(root, "to")).FullName;
        var src = Directory.CreateDirectory(Path.Combine(root, "from")).FullName;
        var tracker = new CaptureTracker();
        var now = DateTime.UtcNow;
        var capture = new Capture(true, dst, src, "", now);
        var path = Path.Combine(src, "ffxiv_12122026_121212_123.PNG");
        Measure("valid completion", 50_000, () =>
        {
            tracker.Accept(capture);
            if (tracker.Complete(false, false, true, path, now) == null) throw new InvalidOperationException();
        });

        // Set up files and verify their bytes outside the measured region.
        var data = new byte[256 * 1024 + 17];
        new Random(1234).NextBytes(data);
        foreach (var copy in new[] { false, true })
        {
            var request = new MoveRequest(path, dst, DateTime.UtcNow);
            var target = Path.Combine(dst, Path.GetFileName(path));
            Measure(copy ? "forced copy" : "rename", 8,
                () =>
                {
                    var moved = SafeMover.Move(request, forceCopy: copy);
                    if (moved.Status != "Moved" || moved.Target != target) throw new InvalidOperationException("Move failed");
                },
                () => File.WriteAllBytes(path, data),
                () =>
                {
                    if (File.Exists(path) || !File.ReadAllBytes(target).AsSpan().SequenceEqual(data))
                        throw new InvalidOperationException("Synthetic data mismatch");
                    File.Delete(target);
                });
        }
    }

    private static void Measure(string label, int n, Action operation, Action? setup = null, Action? verify = null)
    {
        const int rounds = 7;
        var ns = new double[rounds];
        var allocated = new long[rounds];
        var reads = new ulong[rounds];
        var writes = new ulong[rounds];
        var other = new ulong[rounds];
        var batches = setup == null ? 1 : n;
        for (int round = -1; round < rounds; round++)
        {
            long ticks = 0, bytes = 0;
            ulong r = 0, w = 0, o = 0;
            for (int batch = 0; batch < batches; batch++)
            {
                setup?.Invoke();
                var io = Counters();
                var startBytes = GC.GetAllocatedBytesForCurrentThread();
                var start = Stopwatch.GetTimestamp();
                for (int i = 0; i < n / batches; i++) operation();
                ticks += Stopwatch.GetTimestamp() - start;
                bytes += GC.GetAllocatedBytesForCurrentThread() - startBytes;
                var end = Counters();
                r += end.Reads - io.Reads;
                w += end.Writes - io.Writes;
                o += end.Other - io.Other;
                verify?.Invoke();
            }
            if (round < 0) continue;
            ns[round] = ticks * 1e9 / Stopwatch.Frequency / n;
            allocated[round] = bytes / n;
            reads[round] = r;
            writes[round] = w;
            other[round] = o;
        }
        Console.WriteLine($"{label}, n={n} x {rounds}, median ns/op={ns.Order().ElementAt(3):F1}, " +
            $"B/op={allocated.Order().ElementAt(3)}, process IO/round (read/write/other)=" +
            $"{reads.Order().ElementAt(3)}/{writes.Order().ElementAt(3)}/{other.Order().ElementAt(3)}");
    }
}
