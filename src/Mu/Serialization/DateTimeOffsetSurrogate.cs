namespace Mu.Serialization;

using Light.GuardClauses;
using ProtoBuf;
using static Light.GuardClauses.Range;
using static Mu.Serialization.DateTimeOffsetSurrogate_Resources;

/// <summary>
/// Preserves the local clock reading and UTC offset of a timestamp in protobuf.
/// </summary>
[ProtoContract]
internal readonly record struct DateTimeOffsetSurrogate
{
    private const int MaximumOffsetMinutes = 14 * 60;

    /// <summary>
    /// Initializes a new instance of the <see cref="DateTimeOffsetSurrogate"/> struct.
    /// </summary>
    /// <param name="ticks">The tick count for the local clock reading.</param>
    /// <param name="offsetMinutes">The signed number of minutes ahead of UTC.</param>
    public DateTimeOffsetSurrogate(long ticks, int offsetMinutes)
    {
        _ = offsetMinutes.MustBeIn(InclusiveBetween(-MaximumOffsetMinutes, MaximumOffsetMinutes), message: ConstructorOffsetMinutesInvalid);
        _ = ticks.MustBeIn(InclusiveBetween(DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks), message: ConstructorTicksInvalid);

        Ticks = ticks;
        OffsetMinutes = offsetMinutes;
    }

    /// <summary>
    /// Gets the local clock reading.
    /// </summary>
    /// <value>The number of ticks before applying the UTC offset.</value>
    [ProtoMember(1, Name = nameof(Ticks))]
    public long Ticks { get; private init; }

    /// <summary>
    /// Gets the UTC offset in minutes.
    /// </summary>
    /// <value>The signed difference between the local clock and UTC.</value>
    [ProtoMember(2, Name = nameof(OffsetMinutes))]
    public int OffsetMinutes { get; private init; }

    public static implicit operator DateTimeOffset(DateTimeOffsetSurrogate surrogate)
    {
        return new DateTimeOffset(surrogate.Ticks, TimeSpan.FromMinutes(surrogate.OffsetMinutes));
    }

    public static implicit operator DateTimeOffsetSurrogate(DateTimeOffset value)
    {
        return new DateTimeOffsetSurrogate(value.Ticks, (int)value.Offset.TotalMinutes);
    }
}