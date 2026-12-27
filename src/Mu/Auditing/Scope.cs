namespace Mu.Auditing;

/// <summary>
/// Describes the origin of an operation for auditing.
/// </summary>
public enum Scope
{
    /// <summary>
    /// The operation came from outside the application.
    /// </summary>
    External = 0,

    /// <summary>
    /// The application initiated the operation internally.
    /// </summary>
    Internal = 1,
}