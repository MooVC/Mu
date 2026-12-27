namespace Mu.Auditing;

using System;
using Light.GuardClauses;
using static Mu.Auditing.Lease_Resources;

public partial class ScopeManager
{
    private sealed class Lease
        : IDisposable
    {
        private readonly State _state;
        private bool _disposed;

        public Lease(State state)
        {
            _state = state.MustNotBeNull(message: ConstructorStateRequired);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            if (ReferenceEquals(_current.Value, _state))
            {
                _current.Value = _state.Previous;
            }

            _disposed = true;
        }
    }
}