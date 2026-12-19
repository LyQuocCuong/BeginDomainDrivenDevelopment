using Microsoft.Extensions.Logging;

namespace ShopFlow.Ordering.Application.Tests.TestSupport;

public sealed record LogEntry(LogLevel Level, string Message);

/// <summary>A logger that remembers what was written, shared by every category.</summary>
public sealed class LogSink
{
    public List<LogEntry> Entries { get; } = [];
}

public sealed class ListLogger<T>(LogSink sink) : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        lock (sink) sink.Entries.Add(new LogEntry(logLevel, formatter(state, exception)));
    }
}
