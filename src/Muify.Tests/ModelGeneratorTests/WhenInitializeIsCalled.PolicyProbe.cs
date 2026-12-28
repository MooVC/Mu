namespace Muify.ModelGeneratorTests;

using System.Collections.Concurrent;
using Mu.Modelling.State;

public sealed partial class WhenInitializeIsCalled
{
    private sealed class PolicyProbe
    {
        private readonly TaskCompletionSource _emailed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _logged = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _emailAttempts;

        public ConcurrentQueue<(string Policy, Guid Scope, Reference<Guid> Origin, string Payload)> Attempts { get; } = new();

        public Task Completed => Task.WhenAll(_emailed.Task, _logged.Task);

        public Action<string, Reference<Guid>, string> CreateScope()
        {
            var scope = Guid.NewGuid();

            return (policy, origin, payload) =>
            {
                Attempts.Enqueue((policy, scope, origin, payload));

                if (policy == "Log")
                {
                    _ = _logged.TrySetResult();
                }
                else if (Interlocked.Increment(ref _emailAttempts) == 1)
                {
                    throw new InvalidOperationException("The mail server was unavailable.");
                }
                else
                {
                    _ = _emailed.TrySetResult();
                }
            };
        }
    }
}