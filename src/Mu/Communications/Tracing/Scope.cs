namespace Mu.Communications.Tracing;

using Ardalis.GuardClauses;
using Mu.Modelling.Behavior;
using Serilog.Context;
using static Mu.Communications.Tracing.Scope_Resources;

/// <summary>
/// Manages ambient trace ledger scope for nested use case execution.
/// </summary>
public sealed class Scope
    : IDisposable
{
    private static readonly AsyncLocal<Ledger?> _current = new();
    private readonly IDisposable _logContext;
    private readonly Ledger? _previous;

    /// <summary>
    /// Initializes a <see langword="new"/> tracing scope for a use case.
    /// </summary>
    /// <param name="useCase">The use case whose identity supplies the causation identifier.</param>
    public Scope(UseCase useCase)
        : this(GetLedger(useCase))
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> tracing scope with an explicit ledger.
    /// </summary>
    /// <param name="ledger">The ledger to make active until the scope is disposed.</param>
    public Scope(Ledger ledger)
    {
        _previous = _current.Value;
        _current.Value = Ledger = ledger;
        _logContext = LogContext.PushProperty(nameof(Ledger), Ledger, destructureObjects: true);
    }

    /// <summary>
    /// Gets the ledger active for this scope.
    /// </summary>
    /// <value>The trace identifiers attached to log entries in this scope.</value>
    public Ledger Ledger { get; }

    /// <summary>
    /// Restores the previous ambient ledger.
    /// </summary>
    public void Dispose()
    {
        _logContext.Dispose();
        _current.Value = _previous;
    }

    private static Ledger GetLedger(UseCase useCase)
    {
        _ = Guard.Against.Null(useCase, message: GetLedgerUseCaseRequired);

        Ledger? current = _current.Value;

        if (current.HasValue)
        {
            return current.Value.Next(useCase.Identity);
        }

        return new Ledger(useCase.Identity);
    }
}