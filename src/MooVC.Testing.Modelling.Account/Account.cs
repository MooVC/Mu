namespace MooVC.Testing.Modelling.Account;

using Muify.Domain;

/// <summary>
/// Represents the account aggregate used to test generated features.
/// </summary>
[Unit<Guid>]
public sealed partial record Account
{
    /// <summary>
    /// Gets the owner of the account.
    /// </summary>
    /// <value>The owner supplied when the account was opened.</value>
    public Owner Owner { get; init; } = Owner.Unspecified;
}