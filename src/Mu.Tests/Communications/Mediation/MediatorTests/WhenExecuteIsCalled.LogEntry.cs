namespace Mu.Communications.Mediation.MediatorTests;

using Microsoft.Extensions.Logging;

public sealed partial class WhenExecuteIsCalled
{
    private sealed record LogEntry(EventId EventId, Exception? Exception, LogLevel Level, IReadOnlyDictionary<string, object?> Properties);
}