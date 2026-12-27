namespace Mu.Communications.Ipc.WebApi.Composition.ContainerExtensionsTests;

using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Mu.Communications.Tracing;
using Mu.Composition;
using Mu.Configuration;
using SimpleInjector;
using SimpleInjector.Lifestyles;

public sealed class WhenRegisterWebApiClientIsCalled
{
    private const string Address = "http://localhost:5001";

    private const string HeaderName = "X-Feature-Client";

    private const string HeaderValue = "Configured by the host";

    private const int MaximumBufferSize = 1024;

    private const int TimeoutSeconds = 5;

    public interface IDisposableHttpClientFactory : IHttpClientFactory, IDisposable
    {
    }

    [Test]
    public async Task GivenRemoteSettingsThenEachScopeOwnsItsConfiguredHttpClient()
    {
        // Arrange
        using Container container = CreateContainer(out IScribe scribe);
        Remote.WebApiOptions options = CreateOptions();

        // Act
        Container actual = container.RegisterWebApiClient<Client>(options, (http, tracing) => new(http, tracing));
        Client first;
        Client repeated;

        using (var scope = AsyncScopedLifestyle.BeginScope(container))
        {
            first = container.GetInstance<Client>();
            repeated = container.GetInstance<Client>();
        }

        using var next = AsyncScopedLifestyle.BeginScope(container);
        Client second = container.GetInstance<Client>();
        Exception? disposed = Capture(first.Http.CancelPendingRequests);

        // Assert
        _ = await Assert.That(actual).IsSameReferenceAs(container);
        _ = await Assert.That(first).IsSameReferenceAs(repeated);
        _ = await Assert.That(ReferenceEquals(first, second)).IsFalse();
        _ = await Assert.That(ReferenceEquals(first.Http, second.Http)).IsFalse();
        _ = await Assert.That(first.Scribe).IsSameReferenceAs(scribe);
        _ = await Assert.That(second.Http.BaseAddress).IsEqualTo(options.Address);
        _ = await Assert.That(second.Http.MaxResponseContentBufferSize).IsEqualTo((long)MaximumBufferSize);
        _ = await Assert.That(second.Http.Timeout).IsEqualTo(options.Timeout);
        _ = await Assert.That(next.GetDisposables().OfType<HttpClient>()).Contains(second.Http);
        _ = await Assert.That(container.ContainerScope.GetDisposables().OfType<HttpClient>()).IsEmpty();
        _ = await Assert.That(disposed).IsTypeOf<ObjectDisposedException>();
        second.Http.CancelPendingRequests();
    }

    [Test]
    public async Task GivenProvidedFactoryThenNamedClientsAreCreatedOncePerScope()
    {
        // Arrange
        using Container container = CreateContainer(out _);
        IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();
        using var first = new HttpClient();
        using var second = new HttpClient();
        string name = typeof(Client).FullName!;
        _ = factory.CreateClient(name).Returns(first, second);
        container.RegisterInstance(factory);
        _ = container.RegisterWebApiClient<Client>(CreateOptions(), (http, scribe) => new(http, scribe));

        // Act
        Client initial;
        Client repeated;

        using (var scope = AsyncScopedLifestyle.BeginScope(container))
        {
            initial = container.GetInstance<Client>();
            repeated = container.GetInstance<Client>();
        }

        using var next = AsyncScopedLifestyle.BeginScope(container);
        Client following = container.GetInstance<Client>();

        // Assert
        _ = factory.Received(2).CreateClient(name);
        _ = await Assert.That(initial).IsSameReferenceAs(repeated);
        _ = await Assert.That(initial.Http).IsSameReferenceAs(first);
        _ = await Assert.That(following.Http).IsSameReferenceAs(second);
    }

    [Test]
    public async Task GivenFactoryRegisteredAfterTheClientThenRegistrationsRemainOpenAndTheProvidedFactoryIsUsed()
    {
        // Arrange
        using Container container = CreateContainer(out _);
        IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();
        using var http = new HttpClient();
        string name = typeof(Client).FullName!;
        _ = factory.CreateClient(name).Returns(http);
        _ = container.RegisterWebApiClient<Client>(CreateOptions(), (client, scribe) => new(client, scribe));

        // Act
        container.RegisterInstance(factory);
        container.RegisterInstance(new Uri(Address));
        _ = factory.DidNotReceive().CreateClient(Arg.Any<string>());
        using var scope = AsyncScopedLifestyle.BeginScope(container);
        Client actual = container.GetInstance<Client>();

        // Assert
        _ = factory.Received(1).CreateClient(name);
        _ = await Assert.That(actual.Http).IsSameReferenceAs(http);
    }

    [Test]
    public async Task GivenContainerVerificationThenItsHttpClientIsDisposedBeforeAnApplicationScope()
    {
        // Arrange
        using Container container = CreateContainer(out _);
        IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();
        using var first = new HttpClient();
        using var second = new HttpClient();
        _ = factory.CreateClient(typeof(Client).FullName!).Returns(first, second);
        container.RegisterInstance(factory);
        _ = container.RegisterWebApiClient<Client>(CreateOptions(), (http, scribe) => new(http, scribe));

        // Act
        container.Verify();
        Exception? disposed = Capture(first.CancelPendingRequests);
        using var scope = AsyncScopedLifestyle.BeginScope(container);
        Client actual = container.GetInstance<Client>();

        // Assert
        _ = await Assert.That(disposed).IsTypeOf<ObjectDisposedException>();
        _ = await Assert.That(actual.Http).IsSameReferenceAs(second);
        _ = await Assert.That(container.ContainerScope.GetDisposables().OfType<HttpClient>()).IsEmpty();
        second.CancelPendingRequests();
    }

    [Test]
    public async Task GivenFactoryDelegateFailureThenTheHttpClientIsDisposedImmediately()
    {
        // Arrange
        const string failureMessage = "The feature client could not be created.";
        using Container container = CreateContainer(out _);
        IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();
        using var http = new HttpClient();
        _ = factory.CreateClient(typeof(Client).FullName!).Returns(http);
        container.RegisterInstance(factory);
        _ = container.RegisterWebApiClient<Client>(CreateOptions(), (_, _) => throw new InvalidOperationException(failureMessage));
        using var scope = AsyncScopedLifestyle.BeginScope(container);

        // Act
        Exception? exception = Capture(() => _ = container.GetInstance<Client>());
        Exception? disposed = Capture(http.CancelPendingRequests);

        // Assert
        _ = await Assert.That(exception).IsNotNull();
        _ = await Assert.That(disposed).IsTypeOf<ObjectDisposedException>();
    }

    [Test]
    public async Task GivenInvalidSettingsThenTheHttpClientIsDisposedImmediately()
    {
        // Arrange
        using Container container = CreateContainer(out _);
        IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();
        using var http = new HttpClient();
        _ = factory.CreateClient(typeof(Client).FullName!).Returns(http);
        container.RegisterInstance(factory);
        Remote.WebApiOptions options = CreateOptions() with { Timeout = TimeSpan.Zero };
        _ = container.RegisterWebApiClient<Client>(options, (client, scribe) => new(client, scribe));
        using var scope = AsyncScopedLifestyle.BeginScope(container);

        // Act
        Exception? exception = Capture(() => _ = container.GetInstance<Client>());
        Exception? disposed = Capture(http.CancelPendingRequests);

        // Assert
        _ = await Assert.That(exception).IsNotNull();
        _ = await Assert.That(disposed).IsTypeOf<ObjectDisposedException>();
    }

    [Test]
    public async Task GivenProvidedFactoryThenItsLifetimeRemainsOwnedByTheCaller()
    {
        // Arrange
        var factory = Substitute.For<IDisposableHttpClientFactory>();
        using var http = new HttpClient();
        _ = factory.CreateClient(typeof(Client).FullName!).Returns(http);

        // Act
        using (Container container = CreateContainer(out _))
        {
            container.RegisterInstance<IHttpClientFactory>(factory);
            _ = container.RegisterWebApiClient<Client>(CreateOptions(), (client, scribe) => new(client, scribe));
            using var scope = AsyncScopedLifestyle.BeginScope(container);
            _ = container.GetInstance<Client>();
        }

        Exception? disposed = Capture(http.CancelPendingRequests);

        // Assert
        factory.DidNotReceive().Dispose();
        _ = await Assert.That(disposed).IsTypeOf<ObjectDisposedException>();
    }

    [Test]
    public async Task GivenNamedHostClientThenHostHandlersAndHeadersAndFeatureSettingsAreApplied()
    {
        // Arrange
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        using var handler = new RecordingHandler();

        _ = builder.Services
            .AddHttpClient(typeof(Client).FullName!, http => http.DefaultRequestHeaders.Add(HeaderName, HeaderValue))
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        await using WebApplication host = builder.BuildMu(out Container container);
        container.Options.EnableAutoVerification = false;
        Remote.WebApiOptions options = CreateOptions();
        _ = container.RegisterWebApiClient<Client>(options, (http, scribe) => new(http, scribe));
        using var scope = AsyncScopedLifestyle.BeginScope(container);
        Client client = container.GetInstance<Client>();

        // Act
        using HttpResponseMessage response = await client.Http.GetAsync(string.Empty);

        // Assert
        _ = await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        _ = await Assert.That(handler.RecordedAddress).IsEqualTo(options.Address);
        _ = await Assert.That(handler.Header).IsEqualTo(HeaderValue);
        _ = await Assert.That(client.Http.Timeout).IsEqualTo(options.Timeout);
        _ = await Assert.That(client.Http.MaxResponseContentBufferSize).IsEqualTo((long)MaximumBufferSize);
    }

    [Test]
    public async Task GivenMultipleContractsThenTheirHttpClientNamesAreDistinct()
    {
        // Arrange
        using Container container = CreateContainer(out _);
        IHttpClientFactory factory = Substitute.For<IHttpClientFactory>();
        using var first = new HttpClient();
        using var second = new HttpClient();
        _ = factory.CreateClient(typeof(Client).FullName!).Returns(first);
        _ = factory.CreateClient(typeof(SecondClient).FullName!).Returns(second);
        container.RegisterInstance(factory);
        _ = container.RegisterWebApiClient<Client>(CreateOptions(), (http, scribe) => new(http, scribe));
        _ = container.RegisterWebApiClient<SecondClient>(CreateOptions(), (http, scribe) => new(http, scribe));
        using var scope = AsyncScopedLifestyle.BeginScope(container);

        // Act
        Client initial = container.GetInstance<Client>();
        SecondClient following = container.GetInstance<SecondClient>();

        // Assert
        _ = factory.Received(1).CreateClient(typeof(Client).FullName!);
        _ = factory.Received(1).CreateClient(typeof(SecondClient).FullName!);
        _ = await Assert.That(initial.Http).IsSameReferenceAs(first);
        _ = await Assert.That(following.Http).IsSameReferenceAs(second);
    }

    [Test]
    [Arguments(0, "container")]
    [Arguments(1, "options")]
    [Arguments(2, "factory")]
    public async Task GivenNullArgumentThenThrowsArgumentNullException(int argument, string parameter)
    {
        // Arrange
        using var container = new Container();
        Container subject = argument == 0 ? default! : container;
        Remote.WebApiOptions options = argument == 1 ? default! : new();
        Func<HttpClient, IScribe, Client> factory = argument == 2 ? default! : (http, scribe) => new(http, scribe);

        // Act
        Exception? exception = Capture(() => _ = subject.RegisterWebApiClient(options, factory));

        // Assert
        _ = await Assert.That(exception).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)exception!).ParamName).IsEqualTo(parameter);
        _ = await Assert.That(container.ContainerScope.GetDisposables().OfType<HttpClient>()).IsEmpty();
    }

    private static Exception? Capture(Action action)
    {
        try
        {
            action();

            return default;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private static Container CreateContainer(out IScribe scribe)
    {
        var container = new Container();
        container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();
        container.Options.EnableAutoVerification = false;
        scribe = Substitute.For<IScribe>();
        container.RegisterInstance(scribe);

        return container;
    }

    private static Remote.WebApiOptions CreateOptions()
    {
        return new()
        {
            Address = new Uri(Address),
            MaxResponseContentBufferSize = MaximumBufferSize,
            Timeout = TimeSpan.FromSeconds(TimeoutSeconds),
        };
    }

    public sealed record Client(HttpClient Http, IScribe Scribe);

    public sealed record SecondClient(HttpClient Http, IScribe Scribe);

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? Header { get; private set; }

        public Uri? RecordedAddress { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            RecordedAddress = request.RequestUri;
            Header = request.Headers.GetValues(HeaderName).Single();

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}