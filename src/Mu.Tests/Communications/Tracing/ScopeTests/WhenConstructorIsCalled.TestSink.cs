namespace Mu.Communications.Tracing.ScopeTests;

using Serilog.Core;
using Serilog.Events;

public sealed partial class WhenConstructorIsCalled
{
    private sealed class TestSink
        : ILogEventSink
    {
        private readonly List<LogEvent> _events = [];

        public LogEvent[] Events => [.. _events];

        public void Emit(LogEvent logEvent)
        {
            _events.Add(logEvent);
        }
    }
}