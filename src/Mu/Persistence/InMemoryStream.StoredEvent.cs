namespace Mu.Persistence;

using Mu.Communications.Messaging;

public sealed partial class InMemoryStream<TIdentity>
{
    private sealed record StoredEvent(Event Event, TIdentity Identity)
    {
        internal ulong Revision => Event.Revision.Number;
    }
}