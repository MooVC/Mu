namespace Mu.Communications.PubSub;

using Mu.Communications.Messaging;

internal sealed partial class Dispatcher
{
    private sealed record Route(
        string? Name,
        Func<IDeliveryStore> Resolve,
        Func<Event, CancellationToken, Task> Invoke);
}