namespace Mu.Communications.Ipc.WebApi.Composition;

using System.Text.Json;
using Light.GuardClauses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Mu.Composition;
using Mu.Modelling.Behavior;
using Mu.Persistence;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using static Mu.Communications.Ipc.WebApi.Composition.WebApiEndpointRouteBuilderExtensions_Resources;

/// <summary>
/// Maps hosted Mu services to HTTP endpoints.
/// </summary>
public static partial class WebApiEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps a JSON POST endpoint backed by a scoped Mu Web API service.
    /// A reused identity with different content returns HTTP 409 and the conflicting use case identity.
    /// </summary>
    /// <typeparam name="TRequest">The feature request.</typeparam>
    /// <typeparam name="TResult">The successful feature result.</typeparam>
    /// <typeparam name="TService">The hosted Web API service.</typeparam>
    /// <param name="app">The application.</param>
    /// <param name="route">The feature endpoint.</param>
    /// <param name="execute">Executes the hosted feature.</param>
    /// <returns>The mapped endpoint.</returns>
    public static IEndpointConventionBuilder MapWebApiService<TRequest, TResult, TService>(
        WebApplication app,
        string route,
        Func<TService, TRequest, HttpContext, Task<Result<TResult>>> execute)
        where TRequest : UseCase
        where TResult : notnull
        where TService : class
    {
        _ = app.MustNotBeNull(message: MapWebApiServiceAppRequired);
        _ = route.MustNotBeNullOrWhiteSpace(message: MapWebApiServiceRouteRequired);
        _ = execute.MustNotBeNull(message: MapWebApiServiceExecuteRequired);

        Container container = app.GetMuContainer() ?? throw new InvalidOperationException(MapWebApiServiceContainerRequired);

        RequestDelegate handler = async context =>
        {
            if (!context.Request.HasJsonContentType())
            {
                context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;

                return;
            }

            await using Scope scope = AsyncScopedLifestyle.BeginScope(container);
            WebApiServiceOptions<TService> options = container.GetInstance<IOptions<WebApiServiceOptions<TService>>>().Value;
            IHttpMaxRequestBodySizeFeature? limits = context.Features.Get<IHttpMaxRequestBodySizeFeature>();

            if (limits is { IsReadOnly: false })
            {
                limits.MaxRequestBodySize = options.MaxRequestBodySize;
            }

            if (context.Request.ContentLength is long length && options.MaxRequestBodySize is long maximum && length > maximum)
            {
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;

                return;
            }

            TRequest? request;

            try
            {
                request = await JsonSerializer.DeserializeAsync<TRequest>(context.Request.Body, WebApiJson.Options, context.RequestAborted).ConfigureAwait(false);
            }
            catch (JsonException)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;

                return;
            }
            catch (BadHttpRequestException exception)
            {
                context.Response.StatusCode = exception.StatusCode;

                return;
            }

            if (request is null)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;

                return;
            }

            TService service = container.GetInstance<TService>();
            Result<TResult> result;

            try
            {
                result = await execute(service, request, context).ConfigureAwait(false);
            }
            catch (IdempotencyConflictException conflict)
            {
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                context.Response.Headers[IdempotencyHeaders.Conflict] = conflict.Identity.ToString("D");

                return;
            }

            context.Response.StatusCode = result.IsSuccessful ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(Response.FromResult(result), WebApiJson.Options, context.RequestAborted).ConfigureAwait(false);
        };

        return app.MapPost(route, handler);
    }
}