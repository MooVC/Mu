namespace Mu.Infrastructure.Persistence.Marten;

using System.Globalization;
using global::Marten.Schema;
using Light.GuardClauses;
using static Mu.Infrastructure.Persistence.Marten.DeliveryReceipt_Resources;

/// <summary>
/// Records the status of one subscription's delivery of a committed Marten event.
/// Include this document in the Marten schema when deploying migrations explicitly.
/// </summary>
/// <param name="Scope">The stable key for the stream category, fact alias and subscription.</param>
/// <param name="Position">The sequence number assigned by Marten.</param>
/// <param name="Attempts">The number of completed attempts since the last manual retry.</param>
/// <param name="Timestamp">The time of the last attempt according to PostgreSQL.</param>
/// <param name="Error">The exception type on failure, or <see langword="null"/> on success.</param>
/// <param name="Due">The earliest retry time, or <see langword="null"/> for a final result.</param>
[DocumentAlias("mu_delivery")]
public sealed record DeliveryReceipt(
    string Scope,
    long Position,
    int Attempts,
    DateTimeOffset Timestamp,
    string? Error = default,
    DateTimeOffset? Due = default)
{
    /// <summary>Gets the document key for the subscription and event.</summary>
    /// <value>The subscription scope and event position joined by a colon.</value>
    public string Id { get; init; } = Key(Scope, Position);

    /// <summary>Gets the stable subscription key.</summary>
    /// <value>A key derived from the event schema, category, subscription name and fact filter.</value>
    public string Scope { get; init; } = Scope.MustNotBeNullOrWhiteSpace(message: ConstructorScopeRequired);

    /// <summary>Gets the sequence number assigned by Marten.</summary>
    /// <value>The positive event sequence number in the Marten event log.</value>
    public long Position { get; init; } = Position.MustBePositive(message: ConstructorPositionRequired);

    /// <summary>Gets the number of completed delivery attempts.</summary>
    /// <value>The number of attempts for this event and subscription since the last manual retry.</value>
    public int Attempts { get; init; } = Attempts.MustBePositive(message: ConstructorAttemptsRequired);

    /// <summary>Builds the document key for a subscription's delivery receipt.</summary>
    /// <param name="scope">The stable subscription key.</param>
    /// <param name="position">The sequence number assigned to the event by Marten.</param>
    /// <returns>The subscription key and the event sequence number separated by a colon.</returns>
    internal static string Key(string scope, long position)
    {
        return string.Concat(scope, ":", position.ToString(CultureInfo.InvariantCulture));
    }
}