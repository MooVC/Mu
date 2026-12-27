namespace Mu.Auditing.Configuration;

/// <summary>
/// Configures which operations are audited and where their audit entries are stored.
/// </summary>
public sealed record AuditOptions
{
    /// <summary>
    /// The audit settings used when the application supplies no overrides.
    /// </summary>
    public static readonly AuditOptions Default = new();

    /// <summary>
    /// Gets the audit scope for operations that change state.
    /// </summary>
    /// <value>The selected scope. The default includes all mutational operations.</value>
    public AuditOperationScope Mutational { get; init; } = AuditOperationScope.All;

    /// <summary>
    /// Gets the audit scope for operations that read state.
    /// </summary>
    /// <value>The selected scope. The default includes only external queries.</value>
    public AuditOperationScope NonMutational { get; init; } = AuditOperationScope.External;

    /// <summary>
    /// Gets the auditor selection.
    /// </summary>
    /// <value>The configured auditor name. The default is <c>InMemory</c>.</value>
    public AuditorType Type { get; init; } = AuditorType.InMemory;
}