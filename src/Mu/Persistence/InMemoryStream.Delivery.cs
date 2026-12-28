namespace Mu.Persistence;

using Mu.Communications.Messaging;

public sealed partial class InMemoryStream<TIdentity>
{
    private sealed record Delivery(Cursor Cursor, int Position, Event Event, Transaction Changes);
}