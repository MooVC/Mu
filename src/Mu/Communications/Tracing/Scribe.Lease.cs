namespace Mu.Communications.Tracing;

using Light.GuardClauses;
using static Mu.Communications.Tracing.Lease_Resources;

/// <content>Restores the previous trace scope when a lease is disposed.</content>
public partial class Scribe
{
    private sealed class Lease
        : IDisposable
    {
        private readonly State _state;

        public Lease(State state)
        {
            _state = state.MustNotBeNull(message: ConstructorStateRequired);
        }

        public void Dispose()
        {
            for (State? current = _current.Value; current is not null; current = current.Previous)
            {
                if (ReferenceEquals(current, _state))
                {
                    Check.InvalidOperation(!ReferenceEquals(_current.Value, current), DisposeScopeOrderRequired);

                    _current.Value = _state.Previous;

                    return;
                }
            }
        }
    }
}