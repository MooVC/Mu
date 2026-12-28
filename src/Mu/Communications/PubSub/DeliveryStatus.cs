namespace Mu.Communications.PubSub;

/// <summary>
/// Describes the outcome of polling one subscription.
/// </summary>
public enum DeliveryStatus
{
    /// <summary>No event is due or another worker owns the subscription.</summary>
    Idle,

    /// <summary>The callback completed and the receipt was committed.</summary>
    Delivered,

    /// <summary>The callback failed and the event is pending retry.</summary>
    Retrying,

    /// <summary>The callback exhausted its attempts and the subscription can advance.</summary>
    DeadLettered,
}