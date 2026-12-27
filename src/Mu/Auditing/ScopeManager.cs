namespace Mu.Auditing;

using System;
using Light.GuardClauses;
using static Mu.Auditing.ScopeManager_Resources;

/// <summary>
/// Maintains a stack of audit scopes for each asynchronous flow.
/// </summary>
public sealed partial class ScopeManager
    : IScopeManager
{
    private static readonly AsyncLocal<State?> _current = new();

    /// <inheritdoc />
    public Scope Scope
    {
        get
        {
            State? current = _current.Value;

            if (current is null)
            {
                return Scope.External;
            }

            return current.Scope;
        }
    }

    /// <inheritdoc />
    public IDisposable Begin(Scope scope)
    {
        _ = scope.MustBeValidEnumValue(message: BeginScopeInvalid);

        State? previous = _current.Value;
        var current = new State(previous, scope);

        _current.Value = current;

        return new Lease(current);
    }
}