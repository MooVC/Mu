namespace Mu.Persistence;

using System.Collections.Immutable;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;

/// <summary>
/// Defines the append-only event stream for aggregate facts.
/// </summary>
/// <remarks>
/// Each committed fact advances its identity's revision by one, starting at one.
/// A batch shares a commit timestamp. Reads return each identity's events in ascending revision order.
/// The built-in providers publish the entire batch to the event log at commit, even without subscribers.
/// </remarks>
/// <typeparam name="TIdentity">The aggregate identity type.</typeparam>
public interface IStream<TIdentity>
    where TIdentity : struct
{
    /// <summary>
    /// Appends an ordered batch of facts to an existing stream at the expected revision.
    /// </summary>
    /// <param name="facts">The facts to commit in enumeration order.</param>
    /// <param name="identity">The identifier of the aggregate stream.</param>
    /// <param name="revision">The expected current revision, before the batch is appended.</param>
    /// <param name="cancellationToken">A token that can cancel the operation.</param>
    /// <returns>The commit timestamp shared by the batch.</returns>
    /// <exception cref="StreamConcurrencyException">The current revision differs from the expected revision.</exception>
    Task<DateTimeOffset> Append(IEnumerable<Fact> facts, TIdentity identity, Revision revision, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a stream with its initial batch of facts.
    /// </summary>
    /// <param name="facts">The initial facts in commit order.</param>
    /// <param name="identity">The identifier of the aggregate stream.</param>
    /// <param name="cancellationToken">A token that can cancel the operation.</param>
    /// <returns>The commit timestamp shared by the initial batch.</returns>
    /// <exception cref="StreamConcurrencyException">A stream already exists for the supplied identity.</exception>
    Task<DateTimeOffset> Initiate(IEnumerable<Fact> facts, TIdentity identity, CancellationToken cancellationToken);

    /// <summary>
    /// Finds events in the stream using the provided filter options.
    /// </summary>
    /// <param name="options">The filters that each event must satisfy.</param>
    /// <param name="cancellationToken">A token that can cancel the operation.</param>
    /// <returns>The matching events in revision order within each stream, or an empty array if none match.</returns>
    Task<ImmutableArray<Event>> Find(FindOptions options, CancellationToken cancellationToken);

    /// <summary>
    /// Provides filtering options for stream queries.
    /// </summary>
    /// <param name="Facts">The allowed concrete fact types. An empty or default array includes all types.</param>
    /// <param name="Committed">The inclusive range of commit timestamps, or the default range to omit this filter.</param>
    /// <param name="Proposed">The inclusive range of proposal timestamps, or the default range to omit this filter.</param>
    /// <param name="Revision">The inclusive range of stream revisions, or the default range to include all revisions.</param>
    /// <param name="Identity">The stream to query. The default identity includes all streams.</param>
    public sealed record FindOptions(
        ImmutableArray<Type> Facts = default,
        Range<DateTimeOffset> Committed = default,
        Range<DateTimeOffset> Proposed = default,
        Range<ulong> Revision = default,
        TIdentity Identity = default);
}