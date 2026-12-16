namespace ShopFlow.Api.Tests;

/// <summary>
/// Lab 28: since the outbox (Lab 29: Wolverine), another module catches up a moment AFTER the response (eventual consistency). A test
/// then polls until the expected state shows up — never a fixed Task.Delay, which is either too short or wasted.
/// </summary>
public static class Eventually
{
    public static async Task<T> Until<T>(Func<Task<T>> probe, Func<T, bool> done, TimeSpan? timeout = null)
    {
        var deadline = DateTimeOffset.UtcNow + (timeout ?? TimeSpan.FromSeconds(10));
        while (true)
        {
            var value = await probe();
            if (done(value) || DateTimeOffset.UtcNow > deadline)
                return value;   // the caller's assertion reports the last value seen
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }
}
