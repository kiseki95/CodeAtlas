using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Services;

public sealed class OutputDirectoryRunGateTests {
    [Fact]
    public async Task EnterAsync_SerializesSameDirectoryButAllowsDifferentDirectories() {
        var root = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        var firstDirectory = Path.Combine(root, "first");
        var secondDirectory = Path.Combine(root, "second");

        using var firstLease = await OutputDirectoryRunGate.EnterAsync(firstDirectory);
        var sameDirectoryWait = OutputDirectoryRunGate.EnterAsync(firstDirectory);
        var differentDirectoryWait = OutputDirectoryRunGate.EnterAsync(secondDirectory);

        Assert.False(sameDirectoryWait.IsCompleted);
        using var differentDirectoryLease = await differentDirectoryWait.WaitAsync(TimeSpan.FromSeconds(2));

        firstLease.Dispose();
        using var sameDirectoryLease = await sameDirectoryWait.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task ProcessRunGate_SerializesResourceIntensiveRuns() {
        using var firstLease = await AnalyzerProcessRunGate.EnterAsync();
        var waitingRun = AnalyzerProcessRunGate.EnterAsync();

        Assert.False(waitingRun.IsCompleted);

        firstLease.Dispose();
        using var secondLease = await waitingRun.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task EnterAsync_AfterCanceledWaiter_CanAcquireDirectoryAgain() {
        var directory = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        using var firstLease = await OutputDirectoryRunGate.EnterAsync(directory);
        using var cancellation = new CancellationTokenSource();
        var canceledWait = OutputDirectoryRunGate.EnterAsync(directory, cancellation.Token);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceledWait);

        firstLease.Dispose();
        using var nextLease = await OutputDirectoryRunGate.EnterAsync(directory).WaitAsync(TimeSpan.FromSeconds(2));
    }
}
