namespace Mu.Persistence;

using Mu.Communications.PubSub;

public sealed partial class InMemoryStream<TIdentity>
{
    private sealed class Cursor
    {
        internal bool Busy { get; set; }

        internal SortedDictionary<long, DeadLetter> DeadLetters { get; } = [];

        internal int Offset { get; set; }

        internal SortedDictionary<int, (int Attempts, DateTimeOffset Due)> Pending { get; } = [];
    }
}