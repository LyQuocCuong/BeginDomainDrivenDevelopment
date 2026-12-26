using System.Diagnostics;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// Lab 37: counts EVERY command sent to PostgreSQL while an action runs — from Npgsql's own tracing, so Wolverine's
/// commands are in it too. <see cref="SqlRecorder"/> only sees what goes through EF Core. Commands of other work running
/// at the same time (background agents, message handlers) belong to another trace and are not counted.
/// </summary>
public static class RoundTrips
{
    private const string SourceName = "ShopFlow.Tests.RoundTrips";
    private static readonly ActivitySource Source = new(SourceName);

    public static async Task<int> CountAsync(Func<Task> act)
    {
        var commands = 0;
        ActivityTraceId trace = default;
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is SourceName or "Npgsql",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity =>
            {
                if (activity.Source.Name == "Npgsql" && activity.TraceId == trace) Interlocked.Increment(ref commands);
            },
        };
        ActivitySource.AddActivityListener(listener);

        using var root = Source.StartActivity("counted")!;
        trace = root.TraceId;
        await act();
        return commands;
    }
}
