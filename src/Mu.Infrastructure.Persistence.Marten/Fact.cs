namespace Mu.Infrastructure.Persistence.Marten;

using System.Text.Json;

/// <summary>
/// Stores a domain fact and its original metadata as a Marten event.
/// </summary>
/// <param name="Alias">The stable name used to resolve the fact type during replay.</param>
/// <param name="CommittedAt">The commit timestamp shared by all facts in the batch, at full tick precision.</param>
/// <param name="Identity">The original identity of the fact.</param>
/// <param name="Proposed">The time at which the domain proposed the fact.</param>
/// <param name="Data">The JSON payload used to reconstruct the domain fact.</param>
public sealed record Fact(string Alias, DateTimeOffset CommittedAt, Guid Identity, DateTimeOffset Proposed, JsonElement Data);