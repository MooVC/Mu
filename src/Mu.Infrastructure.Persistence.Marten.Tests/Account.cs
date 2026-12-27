namespace Mu.Infrastructure.Persistence.Marten;

using System.Text.Json.Serialization;
using Mu.Modelling.Behavior;
using Mu.Modelling.Services;
using Mu.Modelling.State;

internal sealed record Account : Aggregate
{
    internal const string Category = "accounts";
    internal const string CreditAlias = "credited-v1";

    internal static IReadOnlyDictionary<string, Type> FactTypes { get; } = new Dictionary<string, Type>
    {
        [CreditAlias] = typeof(Credited),
        ["closed-v1"] = typeof(Closed),
    };

    internal int Balance { get; init; }

    internal sealed record Closed : Fact<Account>
    {
        [JsonConstructor]
        internal Closed(Guid identity, DateTimeOffset proposed)
            : base(identity, proposed)
        {
        }
    }

    internal sealed record Credited : Fact<Account>
    {
        internal Credited(int amount)
        {
            Amount = amount;
        }

        [JsonConstructor]
        internal Credited(int amount, Guid identity, DateTimeOffset proposed)
            : base(identity, proposed)
        {
            Amount = amount;
        }

        public int Amount { get; }

        public int? Bonus { get; init; }
    }

    internal sealed class Credit : ITransform<Account, Credited>
    {
        public Account Apply(Account aggregate, Credited fact)
        {
            return aggregate with { Balance = aggregate.Balance + fact.Amount + fact.Bonus.GetValueOrDefault() };
        }
    }

    internal sealed record Incompatible : Fact<Account>;

    internal sealed record Deposited(int Amount, Guid Identity, DateTimeOffset Proposed)
        : Fact<Account>(Identity, Proposed);
}