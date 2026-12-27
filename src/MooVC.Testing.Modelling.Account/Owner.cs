namespace MooVC.Testing.Modelling.Account;

/// <summary>
/// Identifies the owner of a test account.
/// </summary>
/// <param name="Name">The name of the account owner.</param>
public sealed partial record Owner(string Name)
{
    /// <summary>
    /// Represents an owner whose name has not been supplied.
    /// </summary>
    public static readonly Owner Unspecified = new();

    private Owner()
        : this(string.Empty)
    {
    }
}