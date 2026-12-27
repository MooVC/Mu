namespace Mu;

using Light.GuardClauses;
using MooVC;
using ProtoBuf;
using static Mu.Range_Resources;

/// <summary>
/// Represents an inclusive range between two comparable values.
/// </summary>
/// <typeparam name="T">The comparable value type bounded by the range.</typeparam>
[ProtoContract]
public readonly record struct Range<T>
    where T : IComparable<T>
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Range{T}"/> record.
    /// </summary>
    /// <param name="from">The inclusive lower bound for the range.</param>
    /// <param name="to">The inclusive upper bound for the range.</param>
    public Range(T from, T to)
    {
        _ = from.MustNotBeNullReference(message: ConstructorFromRequired);
        _ = to.MustNotBeNullReference(message: ConstructorToRequired);

        if (from.CompareTo(to) > 0)
        {
            throw new ArgumentException(ToNotLessThanFromRequired.Format(nameof(From), from, nameof(To), to), nameof(to));
        }

        From = from;
        To = to;
    }

    /// <summary>
    /// Gets the inclusive lower bound for the range.
    /// </summary>
    /// <value>The first value included in the range.</value>
    [ProtoMember(1, Name = nameof(From))]
    public T From { get; }

    /// <summary>
    /// Gets the inclusive upper bound for the range.
    /// </summary>
    /// <value>The last value included in the range.</value>
    [ProtoMember(2, Name = nameof(To))]
    public T To { get; }

    /// <summary>
    /// Converts a tuple to a <see cref="Range{T}"/>.
    /// </summary>
    /// <param name="range">The tuple containing the lower and upper bounds.</param>
    public static implicit operator Range<T>((T From, T To) range)
    {
        return new Range<T>(range.From, range.To);
    }
}