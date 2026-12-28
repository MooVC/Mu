namespace MooVC.Testing.Modelling.Account;

using Light.GuardClauses;
using static MooVC.Testing.Modelling.Account.Owner_Resources;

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

    /// <summary>Gets the owner's name, or empty text for an unspecified owner.</summary>
    /// <value>The supplied name, or an empty string for <see cref="Unspecified"/>.</value>
    public string Name { get; init; } = Name.MustNotBeNull(message: ConstructorNameRequired);
}