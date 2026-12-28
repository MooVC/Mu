namespace Mu.Auditing;

using System;
using Light.GuardClauses;
using Mu.Communications.Messaging;
using static Mu.Auditing.Entry_Resources;

public sealed partial class InMemoryAuditor
{
    /// <summary>
    /// Represents a captured message and its audit outcome or failure.
    /// </summary>
    /// <param name="Identity">The identifier returned when the message was captured.</param>
    /// <param name="Message">The captured message.</param>
    /// <param name="Outcome">The outcome recorded on completion, or <see langword="null"/>.</param>
    /// <param name="Cause">The exception recorded on failure, or <see langword="null"/>.</param>
    public sealed record Entry(Guid Identity, Message Message, Message? Outcome = default, Exception? Cause = default)
    {
        /// <summary>Gets the identity assigned when the audit entry was captured.</summary>
        /// <value>The identifier used to associate the captured message with its outcome or failure.</value>
        public Guid Identity { get; init; } = Identity.MustNotBeDefault(message: ConstructorIdentityRequired);

        /// <summary>Gets the captured message.</summary>
        /// <value>The original message supplied to the auditor.</value>
        public Message Message { get; init; } = Message.MustNotBeNull(message: ConstructorMessageRequired);
    }
}