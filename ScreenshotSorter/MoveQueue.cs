using System.Collections.Concurrent;
using System.Threading.Channels;

namespace ScreenshotSorter;

internal sealed class MoveQueue : IDisposable
{
    private readonly Channel<MoveRequest> requests = Channel.CreateBounded<MoveRequest>(new BoundedChannelOptions(16) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly CancellationTokenSource cancel = new();
    private readonly ConcurrentQueue<MoveResult> results = new();
    private readonly Task worker;
    private readonly Action<Exception> log;
    private volatile bool stopped, disposed;
    public bool Stopped => stopped;
    public MoveQueue(Action<Exception> log) { this.log = log; worker = Task.Run(Work); }
    public bool Enqueue(MoveRequest request) => !disposed && !stopped && requests.Writer.TryWrite(request);
    public bool TryResult(out MoveResult? result) => results.TryDequeue(out result);
    public void Resume() { if (!disposed) stopped = false; }
    private void Report(MoveResult result) { results.Enqueue(result); while (results.Count > 32) results.TryDequeue(out _); }
    private async Task Work()
    {
        try
        {
            await foreach (var request in requests.Reader.ReadAllAsync(cancel.Token))
            {
                if (stopped) { Report(new("Skipped", Path.GetFileName(request.Source))); continue; }
                for (var attempt = 0; attempt < 3; attempt++)
                {
                    try { Report(SafeMover.Move(request, cancel.Token)); break; }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        if (attempt == 2) { stopped = true; log(ex); Report(new("MoveFailed", Path.GetFileName(request.Source))); }
                        else await Task.Delay(500 * (attempt + 1), cancel.Token);
                    }
                }
            }
        }
        catch (OperationCanceledException) { }
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true; requests.Writer.TryComplete(); cancel.Cancel();
        // The worker never calls the framework/UI. A cancelled copy leaves the source in place.
        worker.GetAwaiter().GetResult(); cancel.Dispose();
    }
}
