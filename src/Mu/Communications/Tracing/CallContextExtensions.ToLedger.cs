namespace Mu.Communications.Tracing;

using System;
using Ardalis.GuardClauses;
using Grpc.Core;
using Mu.Modelling.Behavior;
using ProtoBuf.Grpc;
using static Mu.Communications.Tracing.CallContextExtensions_Resources;

/// <summary>
/// Reads trace identifiers from incoming gRPC calls.
/// </summary>
public static partial class CallContextExtensions
{
    /// <summary>
    /// The metadata header containing the causation identifier.
    /// </summary>
    public const string CausationHeader = "causation";

    /// <summary>
    /// The metadata header containing the correlation identifier.
    /// </summary>
    public const string CorrelationHeader = "correlation";

    extension(CallContext context)
    {
        /// <summary>
        /// Restores the trace ledger from request metadata when both identifiers are valid.
        /// </summary>
        /// <param name="useCase">The incoming use case whose identity starts a trace if the metadata is missing or invalid.</param>
        /// <returns>The incoming ledger or a root ledger for this use case.</returns>
        public Ledger ToLedger(UseCase useCase)
        {
            _ = Guard.Against.Null(useCase, message: ToLedgerUseCaseRequired);

            Metadata? headers = context.ServerCallContext?.RequestHeaders;

            if (headers is null)
            {
                return new Ledger(useCase.Identity);
            }

            string? correlationValue = headers?.GetValue(CorrelationHeader);
            string? causationValue = headers?.GetValue(CausationHeader);

            if (!TryParseLedgerIdentifiers(causationValue, correlationValue, out Guid causationId, out Guid correlationId))
            {
                return new Ledger(useCase.Identity);
            }

            return new Ledger(causationId, correlationId);
        }
    }

    private static bool TryParseLedgerIdentifiers(string? causationValue, string? correlationValue, out Guid causationId, out Guid correlationId)
    {
        causationId = Guid.Empty;
        correlationId = Guid.Empty;

        return causationValue is not null
            && correlationValue is not null
            && Guid.TryParse(correlationValue, out correlationId)
            && Guid.TryParse(causationValue, out causationId);
    }
}