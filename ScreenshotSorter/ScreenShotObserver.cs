using System.Runtime.InteropServices;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Photo;
using FFXIVClientStructs.FFXIV.Client.System.File;

namespace ScreenshotSorter;

internal sealed unsafe class ScreenShotObserver : IDisposable
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool Schedule(nint self, nint callback, nint callbackParam);
    private readonly Hook<Schedule> hook;
    private readonly object gate = new();
    private readonly CaptureTracker tracker = new();
    private readonly Func<(bool Enabled, string Destination)> config;
    private readonly IClientState client;
    private readonly IGameGui gui;
    private readonly Action<MoveRequest> enqueue;
    private readonly Action<string> status;
    private readonly IPluginLog log;
    private nint pendingSelf;
    private bool disposed;
    private int failures;

    public ScreenShotObserver(IGameInteropProvider interop, IClientState client, IGameGui gui,
        Func<(bool, string)> config, Action<MoveRequest> enqueue, Action<string> status, IPluginLog log)
    {
        this.client = client; this.gui = gui; this.config = config; this.enqueue = enqueue; this.status = status; this.log = log;
        hook = interop.HookFromAddress<Schedule>((nint)ScreenShot.MemberFunctionPointers.ScheduleScreenShot, Detour);
        try { hook.Enable(); } catch { hook.Dispose(); throw; }
    }
    // FFXIVClientStructs ScreenShotLocation is private, documented at 0x78 (FileAccessPath, 0x210).
    // This overlay is read-only. No callback, screenshot directory, format, or game state is replaced.
    internal static string ReadPath(ScreenShot* shot) => ((FileAccessPath*)((byte*)shot + 0x78))->ToString();
    private bool Detour(nint self, nint callback, nint callbackParam)
    {
        lock (gate)
        {
            Capture? capture = null;
            try
            {
                PollLocked();
                var c = config();
                if (!disposed && failures < 3 && c.Enabled && callback != 0 && tracker.Pending is null)
                {
                    var shot = (ScreenShot*)self;
                    var directory = shot->ThreadPtr == null ? "" : shot->ThreadPtr->ScreenShotStorageDirectory.ToString();
                    capture = new(CaptureTracker.ShouldMove(c.Enabled, client.IsGPosing, gui.GameUiHidden),
                        c.Destination, directory, ReadPath(shot), DateTime.UtcNow);
                }
            }
            catch (Exception ex) { Fail(ex); }
            // Exactly one original call. Exceptions in observation must never repeat game capture.
            var accepted = hook.Original(self, callback, callbackParam);
            if (accepted && capture is not null)
            {
                try
                {
                    // Scheduling initializes the destination on the first screenshot as well.
                    var shot = (ScreenShot*)self;
                    if (shot->ThreadPtr != null)
                        capture = capture with { Directory = shot->ThreadPtr->ScreenShotStorageDirectory.ToString() };
                    tracker.Accept(capture); pendingSelf = self;
                }
                catch (Exception ex) { Fail(ex); }
            }
            return accepted;
        }
    }
    public void Poll() { lock (gate) { if (disposed) return; try { PollLocked(); } catch (Exception ex) { tracker.Clear(); Fail(ex); } } }
    private void PollLocked()
    {
        if (tracker.Pending is not { } pending) return;
        if (DateTime.UtcNow - pending.StartedUtc > TimeSpan.FromSeconds(30)) { tracker.Clear(); status("CaptureUnknown"); return; }
        if ((nint)ScreenShot.Instance() != pendingSelf) { tracker.Clear(); status("CaptureUnknown"); return; }
        var shot = (ScreenShot*)pendingSelf;
        if (shot->ScreenShotRequested || shot->ScreenShotCallbackFunc != null) return;
        var request = tracker.Complete(false, false, shot->ScreenShotResult == ScreenShot.ScreenShotResultCode.Success, ReadPath(shot), DateTime.UtcNow);
        if (request is not null) { enqueue(request); failures = 0; }
        else status(pending.Move ? "CaptureUnknown" : "Kept");
    }
    private void Fail(Exception ex)
    {
        failures++;
        if (failures is 1 or 3) { log.Warning(ex, "Screenshot Sorter observation failed"); status("CaptureUnknown"); }
    }
    public void Dispose() { lock (gate) { if (disposed) return; disposed = true; hook.Disable(); tracker.Clear(); hook.Dispose(); } }
}
