namespace Mu.Modelling.State;

using System.Text.Json.Serialization;
using ProtoBuf;

/// <summary>
/// Represents the revision metadata for an aggregate stream.
/// </summary>
[ProtoContract]
public readonly record struct Revision
{
    /// <summary>
    /// Initializes an unspecified revision.
    /// </summary>
    public Revision()
        : this(DateTimeOffset.MinValue, 0)
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Revision"/> record.
    /// </summary>
    /// <param name="initiatedAt">The timestamp associated with this revision.</param>
    /// <param name="number">The stream position, starting at one for the first committed fact.</param>
    [JsonConstructor]
    public Revision(DateTimeOffset initiatedAt, ulong number)
    {
        InitiatedAt = initiatedAt;
        Number = number;
    }

    /// <summary>
    /// Gets the initiation timestamp for the revision.
    /// </summary>
    /// <value>The timestamp assigned to this revision.</value>
    [ProtoMember(1, Name = nameof(InitiatedAt))]
    public DateTimeOffset InitiatedAt { get; private init; }

    /// <summary>
    /// Gets the monotonically increasing revision number.
    /// </summary>
    /// <value>The position in the stream, or zero for an unspecified revision.</value>
    [ProtoMember(2, Name = nameof(Number))]
    public ulong Number { get; private init; }

    /// <summary>
    /// Increments the revision number and updates the initiation timestamp.
    /// </summary>
    /// <param name="revision">The revision to advance.</param>
    /// <returns>The next revision with the current UTC timestamp.</returns>
    public static Revision operator ++(Revision revision)
    {
        checked
        {
            return new Revision(DateTimeOffset.UtcNow, revision.Number + 1);
        }
    }
}