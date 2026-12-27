namespace Mu.Communications.Ipc.WebApi.Composition.WebApiEndpointRouteBuilderExtensionsTests;

using System.Text.Json;
using Light.GuardClauses.Exceptions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Mu.Composition;
using Mu.Configuration;
using Mu.Persistence;
using Mu.Testing;
using SimpleInjector;

public sealed class WhenMapWebApiServiceIsCalled
{
    private const string Endpoint = "/query";

    [Test]
    [Arguments("app")]
    [Arguments("route")]
    [Arguments("execute")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        await using WebApplication application = WebApplication.CreateBuilder().Build();
        WebApplication app = missing == nameof(app) ? default! : application;
        string route = missing == nameof(route) ? default! : Endpoint;
        Func<object, TestQuery, HttpContext, Task<Result<string>>> execute = missing == nameof(execute) ? default! : Execute;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = WebApiEndpointRouteBuilderExtensions.MapWebApiService(app, route, execute));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenEmptyRouteThenIdentifiesTheArgument()
    {
        // Arrange
        await using WebApplication app = WebApplication.CreateBuilder().Build();
        string route = string.Empty;

        // Act
        EmptyStringException error = Assert.Throws<EmptyStringException>(() =>
            _ = WebApiEndpointRouteBuilderExtensions.MapWebApiService<TestQuery, string, object>(app, route, Execute));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(route));
    }

    [Test]
    public async Task GivenWhiteSpaceRouteThenIdentifiesTheArgument()
    {
        // Arrange
        await using WebApplication app = WebApplication.CreateBuilder().Build();
        const string route = "  ";

        // Act
        WhiteSpaceStringException error = Assert.Throws<WhiteSpaceStringException>(() =>
            _ = WebApiEndpointRouteBuilderExtensions.MapWebApiService<TestQuery, string, object>(app, route, Execute));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(route));
    }

    [Test]
    public async Task GivenApplicationWithoutMuThenRejectsRegistration()
    {
        // Arrange
        await using WebApplication app = WebApplication.CreateBuilder().Build();

        // Act
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() =>
            _ = WebApiEndpointRouteBuilderExtensions.MapWebApiService<TestQuery, string, object>(app, Endpoint, Execute));

        // Assert
        _ = await Assert.That(error.Message).IsEqualTo(WebApiEndpointRouteBuilderExtensions_Resources.MapWebApiServiceContainerRequired);
    }

    [Test]
    public async Task GivenAConflictingRequestThenReturnsConflictWithTheRequestIdentity()
    {
        // Arrange
        const string header = "mu-idempotency-conflict";
        await using WebApplication app = WebApplication.CreateBuilder().BuildMu(out Container container);
        var query = new TestQuery();
        container.RegisterInstance(new TestService(query.Identity));
        _ = container.RegisterWebApiHost<TestService>(new Hosted.WebApiOptions());

        _ = WebApiEndpointRouteBuilderExtensions.MapWebApiService<TestQuery, string, TestService>(
            app,
            Endpoint,
            (service, _, _) => service.Reject());

        var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).Single();
        await using var body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(query, WebApiJson.Options));
        var context = new DefaultHttpContext();
        context.Request.ContentType = "application/json";
        context.Request.Body = body;

        // Act
        await endpoint.RequestDelegate!(context);

        // Assert
        _ = await Assert.That(context.Response.StatusCode).IsEqualTo(StatusCodes.Status409Conflict);
        _ = await Assert.That(context.Response.Headers[header].ToString()).IsEqualTo(query.Identity.ToString("D"));
    }

    private static Task<Result<string>> Execute(object service, TestQuery query, HttpContext context)
    {
        return Task.FromResult<Result<string>>(TestData.ResultValue);
    }

    private sealed class TestService(Guid identity)
    {
        public Task<Result<string>> Reject()
        {
            return Task.FromException<Result<string>>(new IdempotencyConflictException(identity));
        }
    }
}