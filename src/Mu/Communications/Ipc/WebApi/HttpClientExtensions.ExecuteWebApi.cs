namespace Mu.Communications.Ipc.WebApi;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Light.GuardClauses;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;
using Mu.Persistence;
using static Mu.Communications.Ipc.WebApi.HttpClientExtensions_Resources;

/// <summary>
/// Sends use cases to remote Web API endpoints.
/// </summary>
public static partial class HttpClientExtensions
{
    extension(HttpClient client)
    {
        /// <summary>
        /// Executes a use case over HTTP while preserving its identity and trace ledger.
        /// </summary>
        /// <typeparam name="TRequest">The use case contract.</typeparam>
        /// <typeparam name="TResult">The successful result contract.</typeparam>
        /// <param name="route">The feature endpoint.</param>
        /// <param name="request">The use case to execute.</param>
        /// <param name="scribe">The trace scribe.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The application result.</returns>
        /// <exception cref="IdempotencyConflictException">The server rejected reuse of the request identity with different content.</exception>
        public async Task<Result<TResult>> ExecuteWebApi<TRequest, TResult>(
            string route,
            TRequest request,
            IScribe scribe,
            CancellationToken cancellationToken = default)
            where TRequest : UseCase
            where TResult : notnull
        {
            _ = client.MustNotBeNull(message: ExecuteWebApiClientRequired);
            _ = route.MustNotBeNullOrWhiteSpace(message: ExecuteWebApiRouteRequired);
            _ = request.MustNotBeNull(message: ExecuteWebApiRequestRequired);
            _ = scribe.MustNotBeNull(message: ExecuteWebApiScribeRequired);

            using IDisposable scope = scribe.Next(request, out Ledger ledger);

            using var message = new HttpRequestMessage(HttpMethod.Post, route)
            {
                Content = JsonContent.Create(request, options: WebApiJson.Options),
            };

            message.Headers.Add(CallContextExtensions.CausationHeader, ledger.Causation.ToString("D"));
            message.Headers.Add(CallContextExtensions.CorrelationHeader, ledger.Correlation.ToString("D"));

            using HttpResponseMessage response = await client.SendAsync(message, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.Conflict
                && response.Headers.TryGetValues(IdempotencyHeaders.Conflict, out IEnumerable<string>? identities)
                && identities.SequenceEqual([request.Identity.ToString("D")]))
            {
                throw new IdempotencyConflictException(request.Identity);
            }

            if (response.StatusCode != HttpStatusCode.BadRequest)
            {
                _ = response.EnsureSuccessStatusCode();
            }

            try
            {
                Response<TResult>? contract = await response.Content.ReadFromJsonAsync<Response<TResult>>(WebApiJson.Options, cancellationToken).ConfigureAwait(false);

                if (contract is null || contract.IsSuccessful != response.IsSuccessStatusCode)
                {
                    throw new HttpRequestException(ExecuteWebApiResponseInvalid, inner: default, response.StatusCode);
                }

                return contract.ToResult();
            }
            catch (Exception exception) when (exception is JsonException or InvalidOperationException)
            {
                throw new HttpRequestException(ExecuteWebApiResponseInvalid, exception, response.StatusCode);
            }
        }
    }
}