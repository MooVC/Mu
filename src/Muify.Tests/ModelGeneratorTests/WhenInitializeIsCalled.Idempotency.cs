namespace Muify.ModelGeneratorTests;

using System.Net.Http.Json;
using System.Security.Claims;
using global::Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Mu;
using Mu.Auditing;
using Mu.Communications.Ipc;
using Mu.Communications.Ipc.WebApi;
using Mu.Communications.Mediation;
using Mu.Communications.Tracing;
using Mu.Composition;
using Mu.Configuration;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence;
using ProtoBuf.Grpc;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using DependencyScope = SimpleInjector.Scope;
using Metadata = global::Grpc.Core.Metadata;
using Options = Mu.Configuration.Options;

public sealed partial class WhenInitializeIsCalled
{
    private const string LostReplyMessage = "The connection closed after the server committed the mutation.";

    [Test]
    public async Task GivenALostWebApiReplyAfterCommitThenARetryReturnsTheOriginalIdentityAndOnlyOneFact()
    {
        // Arrange
        const string unit = "AccountLostReply";
        const string transport = nameof(IpcType.WebApi);
        const int expectedExecutions = 1;
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type open = await CompileRetryFeature(domain, "Open", CreateWebApiFeatureSource(qualifier, "Open"));
        await using WebApplication host = BuildRetryHost(transport, [open]);
        await host.StartAsync();
        var loss = new LostReplyHandler();
        await using WebApplication consumer = BuildRetryConsumer(host, transport, open, client => client.AddHttpMessageHandler(() => loss));
        Container remote = consumer.GetMuContainer()!;
        UseCase original = CreateMutation(open, HostingPayload);
        UseCase retry = CreateMutation(open, HostingPayload, original);
        IStream<Guid> stream = host.GetMuContainer()!.GetInstance<IStream<Guid>>();

        // Act
        HttpRequestException? failure = await Assert.ThrowsAsync<HttpRequestException>(() => ExecuteMutation<Guid>(remote, original));
        var committed = await stream.Find(new IStream<Guid>.FindOptions(), CancellationToken.None);
        Result<Guid> replayed = await ExecuteMutation<Guid>(remote, retry);
        var history = await stream.Find(new IStream<Guid>.FindOptions(), CancellationToken.None);
        Type invariant = open.Assembly.GetType($"{open.Namespace}.NameInvariant", throwOnError: true)!;
        await host.StopAsync();

        // Assert
        _ = await Assert.That(failure?.Message).IsEqualTo(LostReplyMessage);
        _ = await Assert.That(committed).HasSingleItem();
        _ = await Assert.That(loss.CommittedIdentity).IsNotEqualTo(Guid.Empty);
        _ = await Assert.That(replayed.Value).IsEqualTo(loss.CommittedIdentity);
        _ = await Assert.That((int)invariant.GetProperty("Executions")!.GetValue(default)!).IsEqualTo(expectedExecutions);
        _ = await Assert.That(history).HasSingleItem();
    }

    [Test]
    public async Task GivenTheSameWebApiRequestFromTwoAuthenticatedCallersThenEachCallerReplaysOnlyTheirOwnResult()
    {
        // Arrange
        const string unit = "AccountCallerScope";
        const string transport = nameof(IpcType.WebApi);
        const string callerHeader = "X-Mu-Test-Caller";
        const string firstCaller = "alex";
        const string secondCaller = "jamie";
        const int expectedExecutions = 2;
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type open = await CompileRetryFeature(domain, "Open", CreateWebApiFeatureSource(qualifier, "Open"));
        await using WebApplication host = BuildRetryHost(transport, [open]);

        _ = host.Use((context, next) =>
        {
            string subject = context.Request.Headers[callerHeader].ToString();
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, subject)], "TestAuthentication");
            context.User = new ClaimsPrincipal(identity);

            return next(context);
        });

        await host.StartAsync();

        await using WebApplication first = BuildRetryConsumer(
            host,
            transport,
            open,
            client => client.ConfigureHttpClient(http => http.DefaultRequestHeaders.Add(callerHeader, firstCaller)));

        await using WebApplication second = BuildRetryConsumer(
            host,
            transport,
            open,
            client => client.ConfigureHttpClient(http => http.DefaultRequestHeaders.Add(callerHeader, secondCaller)));

        Container firstClient = first.GetMuContainer()!;
        Container secondClient = second.GetMuContainer()!;
        UseCase request = CreateMutation(open, HostingPayload);
        IStream<Guid> stream = host.GetMuContainer()!.GetInstance<IStream<Guid>>();

        // Act
        Result<Guid> firstCreation = await ExecuteMutation<Guid>(firstClient, request);
        Result<Guid> secondCreation = await ExecuteMutation<Guid>(secondClient, request);
        Result<Guid> firstRetry = await ExecuteMutation<Guid>(firstClient, request);
        Result<Guid> secondRetry = await ExecuteMutation<Guid>(secondClient, request);
        var history = await stream.Find(new IStream<Guid>.FindOptions(), CancellationToken.None);
        Type invariant = open.Assembly.GetType($"{open.Namespace}.NameInvariant", throwOnError: true)!;
        await host.StopAsync();

        // Assert
        _ = await Assert.That(firstCreation.Value).IsNotEqualTo(secondCreation.Value);
        _ = await Assert.That(firstRetry.Value).IsEqualTo(firstCreation.Value);
        _ = await Assert.That(secondRetry.Value).IsEqualTo(secondCreation.Value);
        _ = await Assert.That((int)invariant.GetProperty("Executions")!.GetValue(default)!).IsEqualTo(expectedExecutions);
        _ = await Assert.That(history.Length).IsEqualTo(expectedExecutions);
    }

    [Test]
    public async Task GivenConcurrentWebApiAndGrpcRequestsSharingAStreamThenBothClientsReceiveTheSameCreation()
    {
        // Arrange
        const string unit = "AccountConcurrentRetry";
        const string webApi = nameof(IpcType.WebApi);
        const string grpc = nameof(IpcType.Grpc);
        const int expectedExecutions = 1;
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type open = await CompileRetryFeature(domain, "Open", CreateWebApiFeatureSource(qualifier, "Open"));
        var stream = new InMemoryStream<Guid>();
        await using WebApplication webHost = BuildRetryHost(webApi, [open], stream);
        await using WebApplication grpcHost = BuildRetryHost(grpc, [open], stream);
        await Task.WhenAll(webHost.StartAsync(), grpcHost.StartAsync());
        await using WebApplication webConsumer = BuildRetryConsumer(webHost, webApi, open);
        await using WebApplication grpcConsumer = BuildRetryConsumer(grpcHost, grpc, open);
        UseCase original = CreateMutation(open, HostingPayload);
        UseCase retry = CreateMutation(open, HostingPayload, original);

        // Act
        Result<Guid>[] outcomes = await Task.WhenAll(
            ExecuteMutation<Guid>(webConsumer.GetMuContainer()!, original),
            ExecuteMutation<Guid>(grpcConsumer.GetMuContainer()!, retry));

        var history = await stream.Find(new IStream<Guid>.FindOptions(), CancellationToken.None);
        Type invariant = open.Assembly.GetType($"{open.Namespace}.NameInvariant", throwOnError: true)!;
        await Task.WhenAll(webHost.StopAsync(), grpcHost.StopAsync());

        // Assert
        _ = await Assert.That(outcomes[0].IsSuccessful).IsTrue();
        _ = await Assert.That(outcomes[0].Value).IsNotEqualTo(Guid.Empty);
        _ = await Assert.That(outcomes[1].Value).IsEqualTo(outcomes[0].Value);
        _ = await Assert.That((int)invariant.GetProperty("Executions")!.GetValue(default)!).IsEqualTo(expectedExecutions);
        _ = await Assert.That(history).HasSingleItem();
    }

    [Test]
    [Arguments(nameof(IpcType.Grpc))]
    [Arguments(nameof(IpcType.WebApi))]
    public async Task GivenCreationRetriesAcrossGeneratedServicesThenOnlyTheFirstRequestCommits(string transport)
    {
        // Arrange
        const int expectedExecutions = 1;
        string unit = $"AccountCreateRetry{transport}";
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type open = await CompileRetryFeature(domain, "Open", CreateWebApiFeatureSource(qualifier, "Open"));
        await using WebApplication host = BuildRetryHost(transport, [open]);
        await host.StartAsync();
        Container local = host.GetMuContainer()!;
        await using WebApplication consumer = BuildRetryConsumer(host, transport, open);
        Container remote = consumer.GetMuContainer()!;
        UseCase original = CreateMutation(open, HostingPayload);
        UseCase retry = CreateMutation(open, HostingPayload, original);
        UseCase changed = CreateMutation(open, "A different name", original);

        // Act
        Result<Guid> created = await ExecuteMutation<Guid>(remote, original);
        Result<Guid> repeated = await ExecuteMutation<Guid>(remote, retry);
        Result<Guid> replayed = await ExecuteMutation<Guid>(local, retry, local: true);
        IdempotencyConflictException? conflict = await Assert.ThrowsAsync<IdempotencyConflictException>(() => ExecuteMutation<Guid>(remote, changed));
        IdempotencyConflictException? localConflict = await Assert.ThrowsAsync<IdempotencyConflictException>(() => ExecuteMutation<Guid>(local, changed, local: true));
        IStream<Guid> stream = local.GetInstance<IStream<Guid>>();
        var history = await stream.Find(new IStream<Guid>.FindOptions(), CancellationToken.None);
        Type invariant = open.Assembly.GetType($"{open.Namespace}.NameInvariant", throwOnError: true)!;
        var observed = (UseCase)invariant.GetProperty("LastRequest")!.GetValue(default)!;
        await host.StopAsync();

        // Assert
        _ = await Assert.That(created.IsSuccessful).IsTrue();
        _ = await Assert.That(created.Value).IsNotEqualTo(Guid.Empty);
        _ = await Assert.That(repeated.Value).IsEqualTo(created.Value);
        _ = await Assert.That(replayed.Value).IsEqualTo(created.Value);
        _ = await Assert.That(conflict?.Identity).IsEqualTo(original.Identity);
        _ = await Assert.That(localConflict?.Identity).IsEqualTo(original.Identity);
        _ = await Assert.That(observed.Identity).IsEqualTo(original.Identity);
        _ = await Assert.That(observed.Proposed).IsEqualTo(original.Proposed);
        _ = await Assert.That((int)invariant.GetProperty("Executions")!.GetValue(default)!).IsEqualTo(expectedExecutions);
        _ = await Assert.That(stream).IsTypeOf<InMemoryStream<Guid>>();
        _ = await Assert.That(history).HasSingleItem();
    }

    [Test]
    [Arguments(nameof(IpcType.Grpc))]
    [Arguments(nameof(IpcType.WebApi))]
    public async Task GivenAValidationFailureThenRetriesReplayItAndChangingThePayloadRequiresANewIdentity(string transport)
    {
        // Arrange
        const int expectedExecutions = 2;
        string unit = $"AccountValidationRetry{transport}";
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type open = await CompileRetryFeature(domain, "Open", CreateWebApiFeatureSource(qualifier, "Open"));
        await using WebApplication host = BuildRetryHost(transport, [open]);
        await host.StartAsync();
        Container local = host.GetMuContainer()!;
        await using WebApplication consumer = BuildRetryConsumer(host, transport, open);
        Container remote = consumer.GetMuContainer()!;
        UseCase original = CreateMutation(open, string.Empty);
        UseCase retry = CreateMutation(open, string.Empty, original);
        UseCase changed = CreateMutation(open, HostingPayload, original);
        UseCase corrected = CreateMutation(open, HostingPayload);

        // Act
        Result<Guid> failed = await ExecuteMutation<Guid>(local, original, local: true);
        Result<Guid> replayed = await ExecuteMutation<Guid>(remote, retry);
        IdempotencyConflictException? conflict = await Assert.ThrowsAsync<IdempotencyConflictException>(() => ExecuteMutation<Guid>(remote, changed));
        Result<Guid> accepted = await ExecuteMutation<Guid>(remote, corrected);
        Type invariant = open.Assembly.GetType($"{open.Namespace}.NameInvariant", throwOnError: true)!;
        IStream<Guid> stream = local.GetInstance<IStream<Guid>>();
        var history = await stream.Find(new IStream<Guid>.FindOptions(), CancellationToken.None);
        await host.StopAsync();

        // Assert
        _ = await Assert.That(failed.IsSuccessful).IsFalse();
        _ = await Assert.That(replayed.IsSuccessful).IsFalse();
        _ = await Assert.That(replayed.Failures.Single().ErrorMessage).IsEqualTo(WebApiNameFailure);
        _ = await Assert.That(replayed.Failures.Single().MemberNames.Single()).IsEqualTo("Name");
        _ = await Assert.That(conflict?.Identity).IsEqualTo(original.Identity);
        _ = await Assert.That(accepted.IsSuccessful).IsTrue();
        _ = await Assert.That((int)invariant.GetProperty("Executions")!.GetValue(default)!).IsEqualTo(expectedExecutions);
        _ = await Assert.That(history).HasSingleItem();
    }

    [Test]
    [Arguments(nameof(IpcType.Grpc))]
    [Arguments(nameof(IpcType.WebApi))]
    public async Task GivenATransitionRetryAfterAnotherCommitThenTheOriginalRevisionIsReturnedWithoutAnotherFact(string transport)
    {
        // Arrange
        const string changedName = "The renamed account";
        const string latestName = "The most recent name";
        const ulong initialRevision = 1;
        const ulong changedRevision = 2;
        const ulong latestRevision = 3;
        const int expectedEvents = 3;
        string unit = $"AccountTransitionRetry{transport}";
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type open = await CompileRetryFeature(domain, "Open", CreateHostingFeatureSource(qualifier, "Open"));

        string source = $$"""
            namespace Muify.Service
            {
                public sealed class TransitionalAttribute<TFact> : System.Attribute;
            }

            namespace {{qualifier}}.Rename
            {
                [Muify.Service.Transitional<Renamed>]
                public sealed partial record Rename
                {
                    public string Name { get; init; } = string.Empty;
                }
            }
            """;

        Type rename = await CompileRetryFeature(domain, "Rename", source);
        await using WebApplication host = BuildRetryHost(transport, [open, rename]);
        await host.StartAsync();
        Container local = host.GetMuContainer()!;
        await using WebApplication consumer = BuildRetryConsumer(host, transport, rename);
        Container remote = consumer.GetMuContainer()!;
        Result<Guid> created = await ExecuteMutation<Guid>(local, CreateMutation(open, HostingPayload), local: true);
        var target = new Reference<Guid>(created.Value, initialRevision);
        var next = new Reference<Guid>(created.Value, changedRevision);
        UseCase original = CreateMutation(rename, changedName, target: target);
        UseCase retry = CreateMutation(rename, changedName, original, target);
        UseCase changedTarget = CreateMutation(rename, changedName, original, next);
        UseCase later = CreateMutation(rename, latestName, target: next);

        // Act
        Result<Revision> changed = await ExecuteMutation<Revision>(remote, original);
        Result<Revision> latest = await ExecuteMutation<Revision>(local, later, local: true);
        Result<Revision> repeated = await ExecuteMutation<Revision>(remote, retry);
        Result<Revision> replayed = await ExecuteMutation<Revision>(local, retry, local: true);
        IdempotencyConflictException? conflict = await Assert.ThrowsAsync<IdempotencyConflictException>(() => ExecuteMutation<Revision>(remote, changedTarget));
        IStream<Guid> stream = local.GetInstance<IStream<Guid>>();
        var history = await stream.Find(new IStream<Guid>.FindOptions(Identity: created.Value), CancellationToken.None);
        Type aggregate = domain.Assembly.GetType($"{qualifier}.{unit}", throwOnError: true)!;
        object? persisted = await GetHostingAggregate(local, aggregate, created.Value);
        await host.StopAsync();

        // Assert
        _ = await Assert.That(changed.Value.Number).IsEqualTo(changedRevision);
        _ = await Assert.That(latest.Value.Number).IsEqualTo(latestRevision);
        _ = await Assert.That(repeated.Value).IsEqualTo(changed.Value);
        _ = await Assert.That(replayed.Value).IsEqualTo(changed.Value);
        _ = await Assert.That(conflict?.Identity).IsEqualTo(original.Identity);
        _ = await Assert.That(history.Length).IsEqualTo(expectedEvents);
        _ = await Assert.That(aggregate.GetProperty("Name")!.GetValue(persisted)).IsEqualTo(latestName);
    }

    [Test]
    [Arguments(nameof(IpcType.Grpc))]
    [Arguments(nameof(IpcType.WebApi))]
    public async Task GivenARepeatedQueryThenEachCallStillExecutesTheHandler(string transport)
    {
        // Arrange
        const int expectedExecutions = 2;
        string unit = $"AccountReadRetry{transport}";
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);

        string source = $$"""
            namespace {{qualifier}}.Read;

            using System.Threading;
            using System.Threading.Tasks;
            using Microsoft.Extensions.Configuration;
            using Mu.Communications.Mediation;
            using Mu.Communications.Messaging;
            using Mu.Composition;
            using Mu.Modelling.Behavior;
            using SimpleInjector;

            public sealed partial record Read : Query<{{unit}}>
            {
                public Read()
                {
                }

                public sealed partial record Result(int Count);
            }

            public sealed class Handler : IHandler<Read, Read.Result>, IRegistrar
            {
                public static int Executions { get; private set; }

                static void IRegistrar.Register(IConfiguration configuration, Container container)
                {
                    container.Register<IHandler<Read, Read.Result>, Handler>(Lifestyle.Scoped);
                }

                public Task<Outcome<Read.Result>> Handle(Intent<Read> intent, CancellationToken cancellationToken)
                {
                    Executions++;

                    return Task.FromResult(intent.Yields<Read.Result>(new Read.Result(Executions)));
                }
            }
            """;

        Type read = await CompileRetryFeature(domain, "Read", source);
        Type handler = read.Assembly.GetType($"{read.Namespace}.Handler", throwOnError: true)!;
        await using WebApplication host = BuildRetryHost(transport, [read]);
        await host.StartAsync();
        Container local = host.GetMuContainer()!;
        await using WebApplication consumer = BuildRetryConsumer(host, transport, read);
        Container remote = consumer.GetMuContainer()!;
        var request = (UseCase)Activator.CreateInstance(read)!;

        // Act
        using (DependencyScope scope = AsyncScopedLifestyle.BeginScope(local))
        {
            await InvokeRetryService(local, request, local: true);
        }

        using (DependencyScope scope = AsyncScopedLifestyle.BeginScope(remote))
        {
            await InvokeRetryService(remote, request, local: false);
        }

        await host.StopAsync();

        // Assert
        _ = await Assert.That((int)handler.GetProperty("Executions")!.GetValue(default)!).IsEqualTo(expectedExecutions);
    }

    [Test]
    [Arguments(StatusCode.AlreadyExists, false)]
    [Arguments(StatusCode.AlreadyExists, true)]
    [Arguments(StatusCode.PermissionDenied, true)]
    public async Task GivenAnUnrelatedGrpcErrorThenTheGeneratedClientPreservesTheOriginalFailure(StatusCode status, bool hasTrailer)
    {
        // Arrange
        string unit = $"AccountRpcError{status}{hasTrailer}";
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type feature = await CompileRetryFeature(domain, "Conflict", CreateHostingFeatureSource(qualifier, "Conflict"));
        Type contract = feature.Assembly.GetType($"{feature.Namespace}.IConflictService+IGrpc", throwOnError: true)!;
        Type clientType = feature.Assembly.GetType($"{feature.Namespace}.ConflictService+Grpc+Client", throwOnError: true)!;
        object proxy = Substitute.For([contract], []);
        object client = Activator.CreateInstance(clientType, proxy, new Scribe(), TimeSpan.FromSeconds(10))!;
        UseCase request = CreateMutation(feature, HostingPayload);
        var trailers = new Metadata();

        if (hasTrailer)
        {
            Guid identity = status == StatusCode.AlreadyExists ? Guid.NewGuid() : request.Identity;
            trailers.Add(IdempotencyHeaders.Conflict, identity.ToString("D"));
        }

        var original = new RpcException(new Status(status, "Unrelated failure"), trailers);
        var operation = (ValueTask<Result<Guid>>)contract.GetMethod(feature.Name)!.Invoke(proxy, [request, default(CallContext)])!;
        _ = operation.ReturnsForAnyArgs(_ => ValueTask.FromException<Result<Guid>>(original));

        // Act
        RpcException? error = await Assert.ThrowsAsync<RpcException>(() => (Task)clientType.GetMethod(feature.Name)!.Invoke(client, [request, CancellationToken.None])!);

        // Assert
        _ = await Assert.That(error).IsSameReferenceAs(original);
    }

    private static WebApplication BuildRetryHost(string transport, Type[] requests, IStream<Guid>? stream = default)
    {
        string[] features = requests.Select(request => request.Name).ToArray();
        WebApplicationBuilder builder = transport == nameof(IpcType.Grpc) ? CreateHostingBuilder(features) : CreateWebApiBuilder(features);
        WebApplication host = builder.BuildMu(out Container container);

        if (stream is not null)
        {
            container.RegisterInstance(stream);
        }

        foreach (Type request in requests)
        {
            _ = InvokeFeatureBuild(request.Assembly, request.Namespace!, request.Name, host);
        }

        return host;
    }

    private static WebApplication BuildRetryConsumer(WebApplication host, string transport, Type request, Action<IHttpClientBuilder>? configure = default)
    {
        var address = new Uri(GetHostingAddress(host));

        var options = new Options
        {
            Mode = ModeType.Remote,
            Remote = new Remote
            {
                Ipc = transport,
                Grpc = new Remote.GrpcOptions { Address = address },
                WebApi = new Remote.WebApiOptions { Address = address },
            },
        };

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        configure?.Invoke(builder.Services.AddHttpClient($"{request.Namespace}.I{request.Name}Service"));
        WebApplication consumer = builder.BuildMu(out Container container);
        _ = InvokeModeRegistration(request.Assembly, request.Namespace!, container, options, typeof(Options));
        _ = container.RegisterDefaults(consumer.Configuration);

        return consumer;
    }

    private static async Task<Type> CompileRetryFeature(HostingProject domain, string feature, string source)
    {
        string qualifier = $"{domain.Assembly.GetName().Name}.{feature}";
        HostingProject project = await CompileHostingProject(source, qualifier, OutputKind.DynamicallyLinkedLibrary, "Definitions.cs", domain.Reference);

        return project.Assembly.GetType($"{qualifier}.{feature}", throwOnError: true)!;
    }

    private static UseCase CreateMutation(Type type, string name, UseCase? original = default, Reference<Guid>? target = default)
    {
        var request = (UseCase)Activator.CreateInstance(type)!;
        type.GetProperty("Name")!.SetValue(request, name);

        if (original is not null)
        {
            typeof(Causal).GetProperty(nameof(Causal.Identity))!.SetValue(request, original.Identity);
            typeof(Causal).GetProperty(nameof(Causal.Proposed))!.SetValue(request, original.Proposed);
        }

        if (target is not null)
        {
            type.GetProperty("Target")!.SetValue(request, target.Value);
        }

        return request;
    }

    private static async Task<Result<TResult>> ExecuteMutation<TResult>(Container container, UseCase request, bool local = false)
        where TResult : notnull
    {
        using DependencyScope scope = AsyncScopedLifestyle.BeginScope(container);

        return await (Task<Result<TResult>>)InvokeRetryService(container, request, local);
    }

    private static Task InvokeRetryService(Container container, UseCase request, bool local)
    {
        Type type = request.GetType();
        Type contract = type.Assembly.GetType($"{type.Namespace}.I{type.Name}Service", throwOnError: true)!;

        object service = local
            ? Activator.CreateInstance(
                type.Assembly.GetType($"{type.Namespace}.{type.Name}Service", throwOnError: true)!,
                container.GetInstance<IMediator>(),
                container.GetInstance<IScopeManager>(),
                container.GetInstance<IScribe>())!
            : container.GetInstance(contract);

        return (Task)contract.GetMethod(type.Name)!.Invoke(service, [request, CancellationToken.None])!;
    }

    private sealed class LostReplyHandler : DelegatingHandler
    {
        public Guid CommittedIdentity { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

            if (CommittedIdentity != Guid.Empty || !response.IsSuccessStatusCode)
            {
                return response;
            }

            using (response)
            {
                Response<Guid>? reply = await response.Content.ReadFromJsonAsync<Response<Guid>>(cancellationToken);
                CommittedIdentity = reply!.ToResult().Value;

                throw new HttpRequestException(LostReplyMessage);
            }
        }
    }
}