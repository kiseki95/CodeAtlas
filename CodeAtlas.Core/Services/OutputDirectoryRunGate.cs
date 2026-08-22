using System.Collections.Concurrent;

namespace CodeAtlas.Core.Services;

internal static class OutputDirectoryRunGate {
    private static readonly ConcurrentDictionary<string, GateEntry> Entries = new(StringComparer.OrdinalIgnoreCase);

    public static async Task<IDisposable> EnterAsync(string outputDirectory, CancellationToken cancellationToken = default) {
        var key = Path.TrimEndingDirectorySeparator(Path.GetFullPath(outputDirectory));
        GateEntry entry;

        while (true) {
            entry = Entries.GetOrAdd(key, static _ => new GateEntry());
            lock (entry.SyncRoot) {
                if (entry.IsRetired) {
                    continue;
                }

                entry.ReferenceCount++;
                break;
            }
        }

        try {
            await entry.Semaphore.WaitAsync(cancellationToken);
            return new GateLease(key, entry);
        } catch {
            ReleaseReference(key, entry, false);
            throw;
        }
    }

    private static void ReleaseReference(string key, GateEntry entry, bool releaseSemaphore) {
        if (releaseSemaphore) {
            entry.Semaphore.Release();
        }

        lock (entry.SyncRoot) {
            entry.ReferenceCount--;
            if (entry.ReferenceCount != 0) {
                return;
            }

            entry.IsRetired = true;
            Entries.TryRemove(new KeyValuePair<string, GateEntry>(key, entry));
        }
    }

    private sealed class GateEntry {
        public object SyncRoot { get; } = new();
        public SemaphoreSlim Semaphore { get; } = new(1, 1);
        public int ReferenceCount { get; set; }
        public bool IsRetired { get; set; }
    }

    private sealed class GateLease(string key, GateEntry entry) : IDisposable {
        private int _disposed;

        public void Dispose() {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) {
                ReleaseReference(key, entry, true);
            }
        }
    }
}
