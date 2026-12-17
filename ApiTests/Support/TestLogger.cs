using Microsoft.Extensions.Logging;

namespace ApiTests.Support;

/// <summary>
/// Captures log entries so tests can assert on failures without mocking
/// ILogger extension methods.
/// </summary>
public sealed class TestLogger<T> : ILogger<T>
{
    public List<TestLogEntry> Entries { get; } = [];

    public IDisposable BeginScope<TState>(TState state) where TState : notnull =>
        NoOpScope.Instance;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        Entries.Add(new TestLogEntry(logLevel, exception, formatter(state, exception)));
    }

    public sealed record TestLogEntry(LogLevel Level, Exception? Exception, string Message);

    private sealed class NoOpScope : IDisposable
    {
        public static readonly NoOpScope Instance = new();

        public void Dispose()
        {
        }
    }
}
