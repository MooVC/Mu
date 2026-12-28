namespace Mu.Communications.Mediation.MediatorTests;

using Microsoft.Extensions.Logging;

public sealed partial class WhenExecuteIsCalled
{
    private sealed class TestLogger
        : ILogger<InMemoryMediator>
    {
        private readonly List<LogEntry> _entries = [];

        public IReadOnlyList<LogEntry> Entries => _entries;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return default;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            IEnumerable<KeyValuePair<string, object?>> values = state is IEnumerable<KeyValuePair<string, object?>> properties
                ? properties
                : throw new InvalidOperationException();

            _entries.Add(new(eventId, exception, logLevel, values.ToDictionary(pair => pair.Key, pair => pair.Value)));
        }
    }
}