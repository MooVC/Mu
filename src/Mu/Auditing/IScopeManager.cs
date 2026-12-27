namespace Mu.Auditing;

/// <summary>
/// Tracks whether the current operation originated inside or outside the application.
/// </summary>
public interface IScopeManager
{
    /// <summary>
    /// Gets the current audit scope.
    /// </summary>
    /// <value>The innermost active scope, or <see cref="Scope.External"/> when no scope is active.</value>
    Scope Scope { get; }

    /// <summary>
    /// Begins a nested audit scope for the current asynchronous flow.
    /// </summary>
    /// <param name="scope">The origin to use for operations within this scope.</param>
    /// <returns>A lease that restores the enclosing scope when disposed. Dispose nested leases in reverse order.</returns>
    IDisposable Begin(Scope scope);
}