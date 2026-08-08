namespace CodeAtlas.Core.Services;

internal static class AnalyzerProcessRunGate {
    private static readonly SemaphoreSlim Semaphore = new(1, 1);

    public static async Task<IDisposable> EnterAsync(CancellationToken cancellationToken = default) {
        await Semaphore.WaitAsync(cancellationToken);
        return new GateLease();
    }

    private sealed class GateLease : IDisposable {
        private int _disposed;

        public void Dispose() {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) {
                Semaphore.Release();
            }
        }
    }
}
