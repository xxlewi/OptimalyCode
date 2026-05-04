using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class V4SubscriptionManagerTests
{
    private static V4SubscriptionManager CreateManager(int maxCapacity, int trackingMin, FakeTradeStream stream) =>
        new V4SubscriptionManager(
            stream,
            NullLogger<V4SubscriptionManager>.Instance,
            Options.Create(new SolanaOptions
            {
                V4MaxTrackedMints = maxCapacity,
                V4TrackingWindowMinutes = trackingMin
            }));

    [Fact]
    public async Task Subscribe_AddsMint_TracksIt()
    {
        var stream = new FakeTradeStream();
        var mgr = CreateManager(maxCapacity: 5, trackingMin: 60, stream);

        await mgr.SubscribeAsync("mint1");

        Assert.Equal(1, mgr.TrackedCount);
        Assert.Contains("mint1", mgr.GetTrackedMints());
        Assert.Contains("mint1", stream.Subscribed);
    }

    [Fact]
    public async Task Subscribe_DuplicateMint_DoesNotIncreaseCount()
    {
        var stream = new FakeTradeStream();
        var mgr = CreateManager(maxCapacity: 5, trackingMin: 60, stream);

        await mgr.SubscribeAsync("mint1");
        await mgr.SubscribeAsync("mint1");

        Assert.Equal(1, mgr.TrackedCount);
        // Subscribe na stream se zavolá jen poprvé
        Assert.Equal(1, stream.Subscribed.Count);
    }

    [Fact]
    public async Task Subscribe_OverCapacity_EvictsOldest()
    {
        var stream = new FakeTradeStream();
        var mgr = CreateManager(maxCapacity: 2, trackingMin: 60, stream);

        await mgr.SubscribeAsync("mint1");
        await Task.Delay(10);
        await mgr.SubscribeAsync("mint2");
        await Task.Delay(10);
        await mgr.SubscribeAsync("mint3"); // capacity exceeded → evict mint1

        Assert.Equal(2, mgr.TrackedCount);
        Assert.DoesNotContain("mint1", mgr.GetTrackedMints());
        Assert.Contains("mint2", mgr.GetTrackedMints());
        Assert.Contains("mint3", mgr.GetTrackedMints());
        Assert.Contains("mint1", stream.Unsubscribed); // evicted = unsubscribed
    }

    [Fact]
    public async Task Unsubscribe_RemovesMint_NotifiesStream()
    {
        var stream = new FakeTradeStream();
        var mgr = CreateManager(maxCapacity: 5, trackingMin: 60, stream);

        await mgr.SubscribeAsync("mint1");
        await mgr.UnsubscribeAsync("mint1");

        Assert.Equal(0, mgr.TrackedCount);
        Assert.Contains("mint1", stream.Unsubscribed);
    }

    [Fact]
    public async Task Unsubscribe_UnknownMint_NoOp()
    {
        var stream = new FakeTradeStream();
        var mgr = CreateManager(maxCapacity: 5, trackingMin: 60, stream);

        await mgr.UnsubscribeAsync("mint-unknown");

        Assert.Equal(0, mgr.TrackedCount);
        Assert.Empty(stream.Unsubscribed);
    }

    [Fact]
    public async Task GetExpiredMints_ReturnsOnlyOldEnough()
    {
        var stream = new FakeTradeStream();
        // Tracking window 0 minutes → vše hned vyprší
        var mgr = CreateManager(maxCapacity: 10, trackingMin: 0, stream);

        await mgr.SubscribeAsync("mint1");
        await Task.Delay(50); // > 0 ms = past threshold

        var expired = mgr.GetExpiredMints();
        Assert.Contains("mint1", expired);
    }

    [Fact]
    public async Task GetExpiredMints_FreshSubscription_NotExpired()
    {
        var stream = new FakeTradeStream();
        var mgr = CreateManager(maxCapacity: 10, trackingMin: 60, stream);

        await mgr.SubscribeAsync("mint1");

        var expired = mgr.GetExpiredMints();
        Assert.DoesNotContain("mint1", expired);
    }

    [Fact]
    public async Task EmptyMint_Ignored()
    {
        var stream = new FakeTradeStream();
        var mgr = CreateManager(maxCapacity: 5, trackingMin: 60, stream);

        await mgr.SubscribeAsync("");

        Assert.Equal(0, mgr.TrackedCount);
    }

    [Fact]
    public void MaxCapacity_ReflectsConfig()
    {
        var stream = new FakeTradeStream();
        var mgr = CreateManager(maxCapacity: 42, trackingMin: 60, stream);
        Assert.Equal(42, mgr.MaxCapacity);
    }

    private sealed class FakeTradeStream : ITokenTradeStream
    {
        public List<string> Subscribed { get; } = new();
        public List<string> Unsubscribed { get; } = new();
        public string ConnectionState => "Test";
        public int TotalTradesReceived => 0;

        public Task SubscribeMintsAsync(IReadOnlyList<string> mints, CancellationToken ct = default)
        {
            Subscribed.AddRange(mints);
            return Task.CompletedTask;
        }

        public Task UnsubscribeMintsAsync(IReadOnlyList<string> mints, CancellationToken ct = default)
        {
            Unsubscribed.AddRange(mints);
            return Task.CompletedTask;
        }
    }
}
