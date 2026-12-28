namespace Mu.Communications.PubSub;

using Light.GuardClauses;
using static Mu.Communications.PubSub.DeadLetter_Resources;

/// <summary>
/// Describes an event that exhausted its attempts for one subscription.
/// </summary>
public sealed record DeadLetter
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="DeadLetter"/> record.
    /// </summary>
    /// <param name="position">The position of the event in committed history.</param>
    /// <param name="attempts">The number of failed attempts.</param>
    /// <param name="failedAt">The time of the last failed attempt.</param>
    /// <param name="error">The exception type without the message or payload.</param>
    public DeadLetter(long position, int attempts, DateTimeOffset failedAt, string error)
    {
        Position = position.MustBePositive(message: ConstructorPositionRequired);
        Attempts = attempts.MustBePositive(message: ConstructorAttemptsRequired);
        FailedAt = failedAt.MustNotBeDefault(message: ConstructorFailedAtRequired);
        Error = error.MustNotBeNullOrWhiteSpace(message: ConstructorErrorRequired);
    }

    /// <summary>Gets the number of failed attempts.</summary>
    /// <value>The number of unsuccessful deliveries for this subscription since the last manual retry.</value>
    public int Attempts { get; }

    /// <summary>Gets the exception type.</summary>
    /// <value>The name of the exception type that caused the last failure, without the exception message or event payload.</value>
    public string Error { get; }

    /// <summary>Gets the time of the last failed attempt.</summary>
    /// <value>The timestamp of the failure that exhausted the subscription's attempts.</value>
    public DateTimeOffset FailedAt { get; }

    /// <summary>Gets the position used to retry this event.</summary>
    /// <value>The event log position to pass to <see cref="IDeliveryStore.Retry"/> for this subscription.</value>
    public long Position { get; }
}