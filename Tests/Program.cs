using System.Security.Cryptography;
using System.Text.Json;
using ScreenshotSorter;

var root = Path.GetFullPath(args[0]); Directory.CreateDirectory(root);
var count = 0;
void Check(bool test, string message) { count++; if (!test) throw new Exception(message); }
void Throws(Action action, string message) { var threw = false; try { action(); } catch { threw = true; } Check(threw, message); }
var src = Path.Combine(root, "source"); var dst = Path.Combine(root, "dest");
Directory.CreateDirectory(src); Directory.CreateDirectory(dst);
var now = DateTime.UtcNow;
foreach (var enabled in new[] { false, true }) foreach (var gpose in new[] { false, true }) foreach (var hidden in new[] { false, true })
    Check(CaptureTracker.ShouldMove(enabled, gpose, hidden) == (enabled && !gpose && !hidden), "truth table");
var tracker = new CaptureTracker();
var path = Path.Combine(src, "ffxiv_20261104.png");
Capture Capture(bool move = true) => new(move, dst, src, Path.Combine(src, "ffxiv_previous.png"), now);
tracker.Accept(Capture());
Check(tracker.Complete(true, false, true, path, now) is null && tracker.Pending is not null, "wait for request");
Check(tracker.Complete(false, true, true, path, now) is null && tracker.Pending is not null, "wait for completion callback");
Check(tracker.Complete(false, false, true, path, now) is { Source: var s } && s == path, "completed exact path");
Check(tracker.Complete(false, false, true, path, now) is null, "no duplicates");
tracker.Accept(Capture(false)); Check(tracker.Complete(false, false, true, path, now) is null, "protected capture remains protected");
tracker.Accept(Capture()); Check(tracker.Complete(false, false, false, path, now) is null, "failed capture");
tracker.Accept(Capture()); Check(tracker.Complete(false, false, true, Path.Combine(dst, "ffxiv_wrong.png"), now) is null, "other directory");
tracker.Accept(Capture()); Check(tracker.Complete(false, false, true, Path.Combine(src, "other.png"), now) is null, "unrelated file");
tracker.Accept(Capture()); Check(tracker.Complete(false, false, true, Capture().PreviousPath, now) is null, "old screenshot path");
tracker.Accept(Capture()); Check(tracker.Complete(false, false, true, path, now.AddSeconds(31)) is null, "timeout");
tracker.Accept(Capture()); Check(tracker.Complete(false, false, true, path, now.AddSeconds(-1)) is null, "clock rollback");
foreach (var bad in new[] { "", "relative", "C:relative", "\\\\server\\share", "C:\\folder:stream", "C:\\foo*" }) Throws(() => Paths.NormalizeDestination(bad), "bad path " + bad);

var bytes = RandomNumberGenerator.GetBytes(500001);
string Create(string name) { var f = Path.Combine(src, "ffxiv_" + name + ".png"); File.WriteAllBytes(f, bytes); return f; }
void MoveCheck(string file, bool copy)
{
    var result = SafeMover.Move(new(file, dst, DateTime.UtcNow), forceCopy: copy);
    Check(result.Status == "Moved" && !File.Exists(file) && result.Target is not null, "move result " + result.Status);
    Check(File.ReadAllBytes(result.Target!).SequenceEqual(bytes), "exact content");
}
MoveCheck(Create("rename"), false);
MoveCheck(Create("copy"), true);
var collision = Create("collision"); var existing = Path.Combine(dst, Path.GetFileName(collision));
File.WriteAllText(existing, "untouched"); MoveCheck(collision, false); Check(File.ReadAllText(existing) == "untouched", "rename collision preserved");
collision = Create("collision-copy"); existing = Path.Combine(dst, Path.GetFileName(collision));
File.WriteAllText(existing, "untouched"); MoveCheck(collision, true); Check(File.ReadAllText(existing) == "untouched", "copy collision preserved");
var failure = Create("failure");
Throws(() => SafeMover.Move(new(failure, dst, DateTime.UtcNow), forceCopy: true, fault: _ => throw new IOException("injected")), "copy failure");
Check(File.Exists(failure) && !Directory.EnumerateFiles(dst, ".screenshotsorter-*").Any(), "source retained and temp cleaned");
var committed = Create("committed");
var outcome = SafeMover.Move(new(committed, dst, DateTime.UtcNow), forceCopy: true, fault: phase => { if (phase == "committed") throw new IOException("delete failed"); });
Check(outcome.Status == "CopiedOriginalKept" && File.Exists(committed) && File.Exists(outcome.Target), "committed copy never retried/deleted");
var same = Create("same"); Throws(() => SafeMover.Move(new(same, src, DateTime.UtcNow)), "same path rejected"); Check(File.Exists(same), "same source kept");
var stale = Create("stale"); File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddDays(-1));
Throws(() => SafeMover.Move(new(stale, dst, DateTime.UtcNow)), "stale screenshot rejected"); Check(File.Exists(stale), "old screenshot kept");
using (var held = new FileStream(failure, FileMode.Open, FileAccess.Read, FileShare.None))
    Throws(() => SafeMover.Move(new(failure, dst, DateTime.UtcNow)), "locked source rejected");
using (var cancel = new CancellationTokenSource()) { cancel.Cancel(); Throws(() => SafeMover.Move(new(failure, dst, DateTime.UtcNow), cancel.Token, true), "cancelled move"); }
Check(File.Exists(failure), "cancellation source kept");
var logCount = 0;
using (var queue = new MoveQueue(_ => Interlocked.Increment(ref logCount)))
{
    Check(queue.Enqueue(new(Path.Combine(src, "ffxiv_missing.png"), dst, DateTime.UtcNow)), "queue accepts");
    Check(SpinWait.SpinUntil(() => queue.Stopped, 5000), "finite retries stop");
    Check(logCount == 1, "one failure notification"); Check(!queue.Enqueue(new(failure, dst, DateTime.UtcNow)), "stopped queue rejects");
    queue.Resume(); Check(!queue.Stopped, "manual resume");
}
var cfg = Path.Combine(root, "config.json");
using (var store = new ConfigurationStore(cfg))
{
    store.Edit(c => c.Language = "ja"); store.Flush(); var writes = store.Writes;
    for (var i = 0; i < 10; i++) store.Tick(long.MaxValue - 100000 + i);
    Check(store.Writes == writes, "unchanged intervals zero writes");
    store.Edit(c => c.Enabled = true); store.Edit(c => c.Enabled = false); store.Flush(); Check(store.Writes == writes, "reverted edits zero writes");
    for (var i = 0; i < 10; i++) store.Edit(c => c.Destination = dst + i);
    Check(store.Writes == writes, "UI edits deferred"); store.Flush(); Check(store.Writes == writes + 1, "edits coalesced");
    for (var i = 0; i < 5; i++) { store.Edit(c => c.Destination = dst + "save" + i); store.Flush(); }
    Check(Directory.GetFiles(root, "config.json.bak.*").Length == 3, "three valid backups");
    store.Edit(c => c.Language = "de"); store.Dispose(); Check(File.ReadAllText(cfg).Contains("de"), "dispose flush");
    var after = store.Writes; store.Edit(c => c.Language = "fr"); store.Flush(); Check(after == store.Writes, "no writes after dispose");
    Console.WriteLine($"Configuration commits={store.Writes}, logical bytes={store.LogicalBytes}");
}
File.WriteAllText(cfg, "broken");
using (var recovered = new ConfigurationStore(cfg)) { Check(recovered.Notice == "ConfigRecovered", "backup recovery"); Check(recovered.Value.Destination.EndsWith("save4"), "newest backup used"); }
var blocked = new ConfigurationStore(Path.Combine(root, "blocked.json"), fault: _ => throw new IOException("blocked"));
for (var i = 0; i < 10; i++) blocked.Flush(); Check(blocked.Attempts == 3 && blocked.Notice == "ConfigSaveStopped", "three save attempts"); blocked.Dispose();
var future = Path.Combine(root, "future.json"); File.WriteAllText(future, "{\"Version\":2}");
using (var store = new ConfigurationStore(future)) { store.Edit(c => c.Enabled = true); store.Flush(); Check(store.Writes == 0 && File.ReadAllText(future) == "{\"Version\":2}", "future config preserved"); }
var locales = JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(args[1]))!;
foreach (var item in locales) { Check(item.Value.Length == 7, item.Key + " all languages"); foreach (var value in item.Value) Check(!string.IsNullOrWhiteSpace(value), item.Key + " not empty"); }
Console.WriteLine($"{count} checks passed.");
