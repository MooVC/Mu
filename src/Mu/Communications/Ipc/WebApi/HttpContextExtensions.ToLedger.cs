namespace Mu.Communications.Ipc.WebApi;

using Light.GuardClauses;
using Microsoft.AspNetCore.Http;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;
using static Mu.Communications.Ipc.WebApi.HttpContextExtensions_Resources;

/// <summary>
/// Reads trace information from incoming HTTP requests.
/// </summary>
public static partial class HttpContextExtensions
{
    extension(HttpContext context)
    {
        /// <summary>
        /// Restores incoming causation and correlation, or starts a ledger for the request.
        /// </summary>
        /// <param name="useCase">The incoming use case.</param>
        /// <returns>The incoming ledger.</returns>
        public Ledger ToLedger(UseCase useCase)
        {
            _ = context.MustNotBeNull(message: ToLedgerContextRequired);
            _ = useCase.MustNotBeNull(message: ToLedgerUseCaseRequired);

            if (Guid.TryParse(context.Request.Headers[CallContextExtensions.CausationHeader], out Guid causation)
             && Guid.TryParse(context.Request.Headers[CallContextExtensions.CorrelationHeader], out Guid correlation))
            {
                return new Ledger(causation, correlation);
            }

            return new Ledger(useCase.Identity);
        }
    }
}