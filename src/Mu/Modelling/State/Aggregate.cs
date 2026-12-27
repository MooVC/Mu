namespace Mu.Modelling.State;

using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Mu.Modelling.Behavior;
using ProtoBuf;

/// <summary>
/// Base immutable representation of aggregate state and proposed facts.
/// </summary>
public abstract record Aggregate
{
    /// <summary>
    /// Gets the <see cref="Representation"/> for the aggregate type.
    /// </summary>
    public static readonly Representation Representation = typeof(Aggregate);

    /// <summary>
    /// Gets the last persisted revision of the aggregate, excluding pending propositions.
    /// </summary>
    /// <value>The last committed revision, or the default revision before the first write.</value>
    [JsonInclude]
    public Revision Revision { get; internal init; }

    /// <summary>
    /// Gets a value indicating whether the aggregate has pending propositions.
    /// </summary>
    /// <value><see langword="true"/> if at least one fact awaits persistence.</value>
    [JsonIgnore]
    internal bool HasChanges => Propositions.Length > 0;

    /// <summary>
    /// Gets the facts proposed since the aggregate was loaded.
    /// </summary>
    /// <value>The pending facts in the order they were proposed.</value>
    [JsonPropertyName("$propositions")]
    [JsonInclude]
    internal ImmutableArray<Fact> Propositions { get; init; } = [];
}