namespace MooVC.Testing.Modelling.Account.Open;

using Muify.Service;

/// <summary>
/// Requests the creation of an account for the specified owner.
/// </summary>
[Creational<Opened>]
public sealed partial record Open
{
    /// <summary>
    /// Gets the owner for the new account.
    /// </summary>
    /// <value>The owner to record when opening the account.</value>
    public Owner Owner { get; init; } = Owner.Unspecified;
}