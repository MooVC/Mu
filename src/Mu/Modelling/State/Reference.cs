namespace Mu.Modelling.State;

using System.Text.Json.Serialization;
using Light.GuardClauses;
using ProtoBuf;
using static Mu.Modelling.State.Reference_Resources;

/// <summary>
/// Represents a reference to a specific aggregate identity and revision.
/// </summary>
/// <typeparam name="TIdentity">The type used as aggregate identity.</typeparam>
[ProtoContract]
public readonly record struct Reference<TIdentity>
    where TIdentity : struct
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Reference{TIdentity}"/> record.
    /// </summary>
    /// <param name="identity">The identity of the referenced aggregate.</param>
    /// <param name="revision">The target revision number, or zero to leave it unspecified.</param>
    [JsonConstructor]
    public Reference(TIdentity identity, ulong revision)
    {
        Identity = identity.MustNotBeDefault(message: ConstructorIdentityRequired);
        Revision = revision;
    }

    /// <summary>
    /// Gets a value indicating whether the reference points to an unspecified revision.
    /// </summary>
    /// <value><see langword="true"/> if the revision number is zero.</value>
    [ProtoIgnore]
    public bool IsUnspecified => Revision == ulong.MinValue;

    /// <summary>
    /// Gets the aggregate identity.
    /// </summary>
    /// <value>The identity of the referenced aggregate.</value>
    [ProtoMember(1, Name = nameof(Identity))]
    public TIdentity Identity { get; private init; }

    /// <summary>
    /// Gets the aggregate revision.
    /// </summary>
    /// <value>The target revision number, or zero for an unspecified revision.</value>
    [ProtoMember(2, Name = nameof(Revision))]
    public ulong Revision { get; private init; }

    /// <summary>
    /// Defines an implicit conversion from a <see cref="Reference{TIdentity}"/> to its underlying identity type.
    /// </summary>
    /// <param name="reference">The reference to convert.</param>
    /// <returns>The underlying identity.</returns>
    public static implicit operator TIdentity(Reference<TIdentity> reference)
    {
        return reference.Identity;
    }
}