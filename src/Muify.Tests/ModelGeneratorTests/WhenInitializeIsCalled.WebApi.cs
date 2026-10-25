namespace Muify.ModelGeneratorTests;

using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Mu;
using Mu.Auditing;
using Mu.Auditing.Configuration;
using Mu.Communications.Ipc.WebApi.Composition;
using Mu.Communications.Mediation;
using Mu.Composition;
using Mu.Configuration;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using DependencyScope = SimpleInjector.Scope;
using Options = Mu.Configuration.Options;

public sealed partial class WhenInitializeIsCalled
{
    private const string WebApiNameFailure = "A name is required.";

    [Test]
    [Arguments("malformed", HttpStatusCode.BadRequest)]
    [Arguments("unsupported", HttpStatusCode.UnsupportedMediaType)]
    [Arguments("oversized", HttpStatusCode.RequestEntityTooLarge)]
    public async Task GivenAnInvalidWebApiHttpBodyThenTheRequestIsRejectedBeforeExecutingTheFeature(string kind, HttpStatusCode expectedStatus)
    {
        // Arrange
        const string featureName = "Open";
        const long requestLimit = 64;
        const int payloadLength = 1024;
        const int expectedExecutions = 0;
        string unitName = $"AccountWebApiInvalidBody{kind}";
        string unitNamespace = $"{HostingAreaNamespace}.{unitName}";
        string featureNamespace = $"{unitNamespace}.{featureName}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unitName), unitNamespace);
        HostingProject feature = await CompileHostingProject(CreateWebApiFeatureSource(unitNamespace, featureName), featureNamespace, OutputKind.DynamicallyLinkedLibrary, "Definitions.cs", domain.Reference);
        WebApplicationBuilder builder = CreateWebApiBuilder(featureName);
        _ = builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{featureName}Options:Hosted:WebApi:MaxRequestBodySize"] = requestLimit.ToString(CultureInfo.InvariantCulture),
        });
        await using WebApplication application = InvokeHostingBuild(feature, featureNamespace, featureName, builder);
        await application.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(GetHostingAddress(application)) };
        string payload = kind == "malformed" ? "{" : $$"""{"name":"{{new string('A', payloadLength)}}"}""";
        string contentType = kind == "unsupported" ? "text/plain" : "application/json";
        using var content = new StringContent(payload, Encoding.UTF8, contentType);

        // Act
        using HttpResponseMessage response = await client.PostAsync($"/Testing/Executables/{unitName}/{featureName}", content);
        Type invariant = feature.Assembly.GetType($"{featureNamespace}.NameInvariant", throwOnError: true)!;
        int executions = (int)invariant.GetProperty("Executions")!.GetValue(default)!;
        await application.StopAsync();

        // Assert
        _ = await Assert.That(response.StatusCode).IsEqualTo(expectedStatus);
        _ = await Assert.That(executions).IsEqualTo(expectedExecutions);
    }

    [Test]
    public async Task GivenANonMutationalWebApiFeatureWhenItsGeneratedClientCallsTheServiceThenItsNestedCollectionViewRoundtrips()
    {
        // Arrange
        const string featureName = "Read";
        const string ownerName = "Alex";
        const string summary = "Available accounts";
        const string unitName = "AccountWebApiView";
        const string value = "Primary";
        const int expectedItems = 1;
        string unitNamespace = $"{HostingAreaNamespace}.{unitName}";
        string featureNamespace = $"{unitNamespace}.{featureName}";
        string source = $$"""
            namespace {{featureNamespace}}
            {
                public sealed partial record {{featureName}} : global::Mu.Modelling.Behavior.Query<global::{{unitNamespace}}.{{unitName}}>
                {
                    public {{featureName}}()
                    {
                    }

                    public sealed partial record Result(string Summary, Details[] Details);
                }

                public sealed partial record Details(string Value, Owner Owner);

                public sealed partial record Owner(string Name);

                public sealed class Handler
                    : global::Mu.Communications.Mediation.IHandler<{{featureName}}, {{featureName}}.Result>, global::Mu.Composition.IRegistrar
                {
                    static void global::Mu.Composition.IRegistrar.Register(
                        global::Microsoft.Extensions.Configuration.IConfiguration configuration,
                        global::SimpleInjector.Container container)
                    {
                        container.Register<global::Mu.Communications.Mediation.IHandler<{{featureName}}, {{featureName}}.Result>, Handler>(global::SimpleInjector.Lifestyle.Scoped);
                    }

                    public global::System.Threading.Tasks.Task<global::Mu.Communications.Messaging.Outcome<{{featureName}}.Result>> Handle(
                        global::Mu.Communications.Messaging.Intent<{{featureName}}> intent,
                        global::System.Threading.CancellationToken cancellationToken)
                    {
                        var view = new {{featureName}}.Result("{{summary}}", [new Details("{{value}}", new Owner("{{ownerName}}"))]);

                        return global::System.Threading.Tasks.Task.FromResult(intent.Yields<{{featureName}}.Result>(view));
                    }
                }
            }
            """;
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unitName), unitNamespace);
        HostingProject feature = await CompileHostingProject(source, featureNamespace, OutputKind.ConsoleApplication, "Definitions.cs", domain.Reference);
        await using WebApplication application = InvokeHostingBuild(feature, featureNamespace, featureName, CreateWebApiBuilder(featureName));
        await application.StartAsync();
        WebApplicationBuilder consumerBuilder = CreateWebApiRemoteBuilder(featureName, GetHostingAddress(application));
        await using WebApplication consumer = consumerBuilder.BuildMu(out Container container);
        _ = InvokeModeRegistration(feature.Assembly, featureNamespace, container, consumer.Configuration, typeof(IConfiguration));
        _ = container.RegisterDefaults(consumer.Configuration);
        Type requestType = feature.Assembly.GetType($"{featureNamespace}.{featureName}", throwOnError: true)!;
        Type contract = feature.Assembly.GetType($"{featureNamespace}.I{featureName}Service", throwOnError: true)!;
        object request = Activator.CreateInstance(requestType)!;

        // Act
        object result;

        using (DependencyScope scope = AsyncScopedLifestyle.BeginScope(container))
        {
            object client = container.GetInstance(contract);
            var pending = (Task)contract.GetMethod(featureName)!.Invoke(client, [request, CancellationToken.None])!;
            await pending;
            result = pending.GetType().GetProperty(nameof(Task<object>.Result))!.GetValue(pending)!;
        }

        bool isSuccessful = (bool)result.GetType().GetProperty(nameof(Result<object>.IsSuccessful))!.GetValue(result)!;
        object view = result.GetType().GetProperty(nameof(Result<object>.Value))!.GetValue(result)!;
        var details = (Array)view.GetType().GetProperty("Details")!.GetValue(view)!;
        object detail = details.GetValue(index: 0)!;
        object owner = detail.GetType().GetProperty("Owner")!.GetValue(detail)!;
        await application.StopAsync();

        // Assert
        _ = await Assert.That(isSuccessful).IsTrue();
        _ = await Assert.That(view.GetType().GetProperty("Summary")!.GetValue(view)).IsEqualTo(summary);
        _ = await Assert.That(details.Length).IsEqualTo(expectedItems);
        _ = await Assert.That(detail.GetType().GetProperty("Value")!.GetValue(detail)).IsEqualTo(value);
        _ = await Assert.That(owner.GetType().GetProperty("Name")!.GetValue(owner)).IsEqualTo(ownerName);
        _ = await Assert.That(GetWebApiRoutes(application)).IsEquivalentTo([$"/Testing/Executables/{unitName}/{featureName}"]);
    }

    [Test]
    [Arguments(HostingAreaNamespace, "AccountWebApiFeature", "/Testing/Executables")]
    [Arguments("MooVC.Testing.Platform.Payments.Executables", "AccountWebApiScopedFeature", "/Testing/Platform/Payments/Executables")]
    public async Task GivenAnExecutableWebApiFeatureWhenItsGeneratedClientCallsItsNamespaceRouteThenSuccessAndValidationFailuresRoundtrip(string areaNamespace, string unitName, string routePrefix)
    {
        // Arrange
        const string featureName = "Open";
        const string headerName = "X-Mu-Test-Client";
        const string headerValue = "Configured client";
        const string memberName = "Name";
        const int expectedAudits = 2;
        const int expectedRequests = 3;
        const int timeoutSeconds = 7;
        const long requestLimit = 65536;
        const long responseLimit = 65536;
        string unitNamespace = $"{areaNamespace}.{unitName}";
        string featureNamespace = $"{unitNamespace}.{featureName}";
        string expectedRoute = $"{routePrefix}/{unitName}/{featureName}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unitName, areaNamespace: areaNamespace), unitNamespace);
        HostingProject feature = await CompileHostingProject(
            CreateWebApiFeatureSource(unitNamespace, featureName),
            featureNamespace,
            OutputKind.ConsoleApplication,
            "Definitions.cs",
            domain.Reference);
        WebApplicationBuilder builder = CreateWebApiBuilder(featureName);
        _ = builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{featureName}Options:Hosted:WebApi:MaxRequestBodySize"] = requestLimit.ToString(CultureInfo.InvariantCulture),
        });
        await using WebApplication application = InvokeHostingBuild(feature, featureNamespace, featureName, builder);
        Container container = application.GetMuContainer()!;
        container.RegisterInstance(AuditOptions.Default);
        container.RegisterDecorator(typeof(IHandler<,>), typeof(AuditHandler<,>), Lifestyle.Scoped);
        await application.StartAsync();
        string address = GetHostingAddress(application);
        WebApplicationBuilder consumerBuilder = CreateWebApiRemoteBuilder(featureName, address);
        _ = consumerBuilder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{featureName}Options:Remote:WebApi:MaxResponseContentBufferSize"] = responseLimit.ToString(CultureInfo.InvariantCulture),
            [$"{featureName}Options:Remote:WebApi:Timeout"] = TimeSpan.FromSeconds(timeoutSeconds).ToString(),
        });
        Type contract = feature.Assembly.GetType($"{featureNamespace}.I{featureName}Service", throwOnError: true)!;
        var clients = new List<HttpClient>();
        var tracking = new WebApiTrackingHandler(headerName);
        _ = consumerBuilder.Services
            .AddHttpClient(contract.FullName!, client =>
            {
                client.DefaultRequestHeaders.Add(headerName, headerValue);
                clients.Add(client);
            })
            .AddHttpMessageHandler(() => tracking);
        await using WebApplication consumer = consumerBuilder.BuildMu(out Container clientContainer);
        _ = InvokeModeRegistration(feature.Assembly, featureNamespace, clientContainer, consumer.Configuration, typeof(IConfiguration));
        _ = clientContainer.RegisterDefaults(consumer.Configuration);

        // Act
        (Result<Guid> successful, Guid successfulIdentity) = await SendWebApiCreation(feature, featureNamespace, featureName, clientContainer, HostingPayload);
        (Result<Guid> failed, Guid failedIdentity) = await SendWebApiCreation(feature, featureNamespace, featureName, clientContainer, string.Empty);
        tracking.WaitForCancellation = true;
        using var cancellation = new CancellationTokenSource();
        Task<(Result<Guid> Result, Guid Identity)> cancelled = SendWebApiCreation(feature, featureNamespace, featureName, clientContainer, HostingPayload, cancellation.Token);
        await tracking.Delayed.Task.WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));
        await cancellation.CancelAsync();
        Exception? cancellationFailure = default;

        try
        {
            _ = await cancelled;
        }
        catch (OperationCanceledException exception)
        {
            cancellationFailure = exception;
        }

        Type aggregate = domain.Assembly.GetType($"{unitNamespace}.{unitName}", throwOnError: true)!;
        object? persisted = await GetHostingAggregate(container, aggregate, successful.Value);
        var auditor = (InMemoryAuditor)container.GetInstance<IAuditor>();
        InMemoryAuditor.Entry[] entries = auditor.Entries.ToArray();
        string[] routes = GetWebApiRoutes(application);
        Type service = feature.Assembly.GetType($"{featureNamespace}.{featureName}Service+WebApi+Service", throwOnError: true)!;
        Type settingsType = typeof(WebApiServiceOptions<>).MakeGenericType(service);
        Type settingsContract = typeof(IOptions<>).MakeGenericType(settingsType);
        object configured = container.GetInstance(settingsContract);
        object settings = settingsContract.GetProperty(nameof(IOptions<object>.Value))!.GetValue(configured)!;
        await application.StopAsync();

        // Assert
        _ = await Assert.That(feature.Assembly.EntryPoint).IsNotNull();
        _ = await Assert.That(routes).IsEquivalentTo([expectedRoute]);
        _ = await Assert.That(GetBuildGrpcMethods(application)).IsEmpty();
        _ = await Assert.That(successful.IsSuccessful).IsTrue();
        _ = await Assert.That(successful.Value).IsNotEqualTo(Guid.Empty);
        _ = await Assert.That(persisted).IsNotNull();
        _ = await Assert.That(aggregate.GetProperty(memberName)!.GetValue(persisted)).IsEqualTo(HostingPayload);
        _ = await Assert.That(failed.IsSuccessful).IsFalse();
        ValidationResult failure = await Assert.That(failed.Failures).HasSingleItem();
        _ = await Assert.That(failure.ErrorMessage).IsEqualTo(WebApiNameFailure);
        _ = await Assert.That(failure.MemberNames).IsEquivalentTo([memberName]);
        _ = await Assert.That(entries.Length).IsEqualTo(expectedAudits);
        _ = await Assert.That(entries.Select(entry => entry.Message.Ledger.Correlation)).IsEquivalentTo([successfulIdentity, failedIdentity]);
        _ = await Assert.That(entries.All(entry => entry.Outcome is not null && entry.Cause is null)).IsTrue();
        _ = await Assert.That(clients.Count).IsEqualTo(expectedRequests);
        _ = await Assert.That(clients.All(client => client.BaseAddress == new Uri(address)
            && client.MaxResponseContentBufferSize == responseLimit
            && client.Timeout == TimeSpan.FromSeconds(timeoutSeconds))).IsTrue();
        _ = await Assert.That(tracking.Headers).IsEquivalentTo(Enumerable.Repeat(headerValue, expectedRequests));
        _ = await Assert.That(cancellationFailure is OperationCanceledException).IsTrue();
        _ = await Assert.That(container.GetRegistration(service, throwOnFailure: true)!.Lifestyle).IsSameReferenceAs(container.Options.DefaultScopedLifestyle);
        _ = await Assert.That((long?)settingsType.GetProperty(nameof(WebApiServiceOptions<object>.MaxRequestBodySize))!.GetValue(settings)).IsEqualTo(requestLimit);
    }

    [Test]
    public async Task GivenAWebApiHostWithTwoReferencedFeaturesThenItsBuilderPublishesBothNamespaceRoutesAndRegistersTheDomainOnce()
    {
        // Arrange
        const string firstFeature = "Open";
        const string secondFeature = "Start";
        const string unitName = "AccountWebApiHost";
        const int expectedBindings = 1;
        string unitNamespace = $"{HostingAreaNamespace}.{unitName}";
        string firstNamespace = $"{unitNamespace}.{firstFeature}";
        string secondNamespace = $"{unitNamespace}.{secondFeature}";
        string hostNamespace = $"{unitNamespace}.Host";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unitName, countBindings: true), unitNamespace);
        HostingProject first = await CompileHostingProject(CreateHostingFeatureSource(unitNamespace, firstFeature), firstNamespace, OutputKind.DynamicallyLinkedLibrary, "Definitions.cs", domain.Reference);
        HostingProject second = await CompileHostingProject(CreateHostingFeatureSource(unitNamespace, secondFeature), secondNamespace, OutputKind.DynamicallyLinkedLibrary, "Definitions.cs", domain.Reference);
        HostingProject host = await CompileHostingProject(
            CreateHostingHostSource(hostNamespace),
            hostNamespace,
            OutputKind.ConsoleApplication,
            "Definitions.cs",
            domain.Reference,
            second.Reference,
            first.Reference);
        WebApplicationBuilder builder = CreateWebApiBuilder(firstFeature, secondFeature);
        await using WebApplication application = InvokeHostingBuild(host, hostNamespace, unitName, builder);
        await application.StartAsync();
        string address = GetHostingAddress(application);
        WebApplicationBuilder consumerBuilder = CreateWebApiRemoteBuilder(firstFeature, address);
        await using WebApplication consumer = consumerBuilder.BuildMu(out Container container);
        _ = InvokeModeRegistration(first.Assembly, firstNamespace, container, consumer.Configuration, typeof(IConfiguration));
        var remote = new Options
        {
            Mode = ModeType.Remote,
            Remote = new Remote
            {
                Ipc = IpcType.WebApi,
                WebApi = new Remote.WebApiOptions { Address = new Uri(address) },
            },
        };
        _ = InvokeModeRegistration(second.Assembly, secondNamespace, container, remote, typeof(Options));
        _ = container.RegisterDefaults(consumer.Configuration);

        // Act
        (Result<Guid> firstResult, _) = await SendWebApiCreation(first, firstNamespace, firstFeature, container, HostingPayload);
        (Result<Guid> secondResult, _) = await SendWebApiCreation(second, secondNamespace, secondFeature, container, HostingPayload);
        Type aggregate = domain.Assembly.GetType($"{unitNamespace}.{unitName}", throwOnError: true)!;
        int bindings = (int)aggregate.GetProperty("Bindings")!.GetValue(default)!;
        string[] routes = GetWebApiRoutes(application);
        await application.StopAsync();

        // Assert
        _ = await Assert.That(host.Assembly.EntryPoint).IsNotNull();
        _ = await Assert.That(routes).IsEquivalentTo(
        [
            $"/Testing/Executables/{unitName}/{firstFeature}",
            $"/Testing/Executables/{unitName}/{secondFeature}",
        ]);
        _ = await Assert.That(bindings).IsEqualTo(expectedBindings);
        _ = await Assert.That(firstResult.IsSuccessful).IsTrue();
        _ = await Assert.That(secondResult.IsSuccessful).IsTrue();
        _ = await Assert.That(firstResult.Value).IsNotEqualTo(secondResult.Value);
        _ = await Assert.That(GetBuildGrpcMethods(application)).IsEmpty();
    }

    [Test]
    public async Task GivenRemoteWebApiConfigurationThenItsScopedClientUsesItsConfiguredNamedHttpClientWithoutHostedRegistrations()
    {
        // Arrange
        const string address = "http://localhost:50057";
        const string featureName = "Open";
        const string headerName = "X-Mu-Test-Client";
        const string headerValue = "Configured client";
        const string unitName = "AccountWebApiRemote";
        const int timeoutSeconds = 7;
        const long responseLimit = 65536;
        string unitNamespace = $"{HostingAreaNamespace}.{unitName}";
        string featureNamespace = $"{unitNamespace}.{featureName}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unitName), unitNamespace);
        HostingProject feature = await CompileHostingProject(CreateHostingFeatureSource(unitNamespace, featureName), featureNamespace, OutputKind.DynamicallyLinkedLibrary, "Definitions.cs", domain.Reference);
        Type request = feature.Assembly.GetType($"{featureNamespace}.{featureName}", throwOnError: true)!;
        Type contract = feature.Assembly.GetType($"{featureNamespace}.I{featureName}Service", throwOnError: true)!;
        Type service = feature.Assembly.GetType($"{featureNamespace}.{featureName}Service+WebApi+Service", throwOnError: true)!;
        Type expectedClient = feature.Assembly.GetType($"{featureNamespace}.{featureName}Service+WebApi+Client", throwOnError: true)!;
        WebApplicationBuilder builder = CreateWebApiRemoteBuilder(featureName, address);
        var clients = new List<HttpClient>();
        var defaults = new Remote.WebApiOptions();
        _ = builder.Services.AddHttpClient(contract.FullName!, client =>
        {
            client.BaseAddress = defaults.Address;
            client.MaxResponseContentBufferSize = defaults.MaxResponseContentBufferSize;
            client.Timeout = defaults.Timeout;
            client.DefaultRequestHeaders.Add(headerName, headerValue);
            clients.Add(client);
        });
        _ = builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{featureName}Options:Remote:WebApi:MaxResponseContentBufferSize"] = responseLimit.ToString(CultureInfo.InvariantCulture),
            [$"{featureName}Options:Remote:WebApi:Timeout"] = TimeSpan.FromSeconds(timeoutSeconds).ToString(),
        });
        await using WebApplication application = InvokeHostingBuild(feature, featureNamespace, featureName, builder);
        Container container = application.GetMuContainer()!;

        // Act
        object first;
        object repeated;
        HttpClient firstHttpClient;

        using (DependencyScope scope = AsyncScopedLifestyle.BeginScope(container))
        {
            first = container.GetInstance(contract);
            repeated = container.GetInstance(contract);
            firstHttpClient = scope.GetDisposables().OfType<HttpClient>().Single();
        }

        object next;
        HttpClient nextHttpClient;

        using (DependencyScope scope = AsyncScopedLifestyle.BeginScope(container))
        {
            next = container.GetInstance(contract);
            nextHttpClient = scope.GetDisposables().OfType<HttpClient>().Single();
        }

        Type handler = typeof(IHandler<,>).MakeGenericType(request, typeof(Guid));
        Type applicationService = typeof(IService<,>).MakeGenericType(request, typeof(Guid));

        // Assert
        _ = await Assert.That(first.GetType()).IsEqualTo(expectedClient);
        _ = await Assert.That(repeated).IsSameReferenceAs(first);
        _ = await Assert.That(ReferenceEquals(next, first)).IsFalse();
        _ = await Assert.That(clients).IsEquivalentTo([firstHttpClient, nextHttpClient]);
        _ = await Assert.That(ReferenceEquals(firstHttpClient, nextHttpClient)).IsFalse();
        _ = await Assert.That(clients.All(client => client.BaseAddress == new Uri(address)
            && client.MaxResponseContentBufferSize == responseLimit
            && client.Timeout == TimeSpan.FromSeconds(timeoutSeconds))).IsTrue();
        _ = await Assert.That(clients.Select(client => client.DefaultRequestHeaders.GetValues(headerName).Single())).IsEquivalentTo([headerValue, headerValue]);
        _ = await Assert.That(container.ContainerScope.GetDisposables().OfType<HttpClient>()).IsEmpty();
        _ = await Assert.That(container.GetRegistration(contract, throwOnFailure: true)!.Lifestyle).IsSameReferenceAs(container.Options.DefaultScopedLifestyle);
        _ = await Assert.That(container.GetRegistration(handler, throwOnFailure: false)).IsNull();
        _ = await Assert.That(container.GetRegistration(applicationService, throwOnFailure: false)).IsNull();
        _ = await Assert.That(container.GetCurrentRegistrations().Any(registration => registration.ServiceType == service)).IsFalse();
        _ = await Assert.That(GetWebApiRoutes(application)).IsEmpty();
        _ = await Assert.That(GetBuildGrpcMethods(application)).IsEmpty();
    }

    [Test]
    public async Task GivenATransitionalWebApiFeatureWhenItsGeneratedClientTargetsARevisionThenItsRequestAndReturnedRevisionArePreserved()
    {
        // Arrange
        const string featureName = "Rename";
        const string proposedText = "2026-10-14T12:30:00+00:00";
        const string requestIdentityText = "1c4e23ea-ad70-4d66-bf84-31253c42245d";
        const string returnedAtText = "2026-10-14T12:31:00+00:00";
        const string targetIdentityText = "6ccfddf4-8f47-4472-b344-00b0d7433e9b";
        const string targetName = "Target";
        const string unitName = "AccountWebApiTransition";
        const string updatedName = "Updated account";
        const ulong expectedTargetRevision = 17;
        const ulong expectedReturnedRevision = 18;
        string unitNamespace = $"{HostingAreaNamespace}.{unitName}";
        string featureNamespace = $"{unitNamespace}.{featureName}";
        string transitionSource = $$"""
            namespace Muify.Service
            {
                [global::System.AttributeUsage(global::System.AttributeTargets.Class)]
                public sealed class TransitionalAttribute<TFact> : global::System.Attribute;
            }

            namespace {{featureNamespace}}
            {
                [global::Muify.Service.Transitional<Renamed>]
                public sealed partial record {{featureName}}
                {
                    public string Name { get; init; } = global::System.String.Empty;
                }

                public sealed class Handler
                    : global::Mu.Communications.Mediation.IHandler<{{featureName}}, global::Mu.Modelling.State.Revision>, global::Mu.Composition.IRegistrar
                {
                    public static {{featureName}} Received { get; private set; } = new();

                    static void global::Mu.Composition.IRegistrar.Register(
                        global::Microsoft.Extensions.Configuration.IConfiguration configuration,
                        global::SimpleInjector.Container container)
                    {
                        container.Register<global::Mu.Communications.Mediation.IHandler<{{featureName}}, global::Mu.Modelling.State.Revision>, Handler>(global::SimpleInjector.Lifestyle.Scoped);
                    }

                    public global::System.Threading.Tasks.Task<global::Mu.Communications.Messaging.Outcome<global::Mu.Modelling.State.Revision>> Handle(
                        global::Mu.Communications.Messaging.Intent<{{featureName}}> intent,
                        global::System.Threading.CancellationToken cancellationToken)
                    {
                        Received = intent.UseCase;
                        var revision = global::System.Text.Json.JsonSerializer.Deserialize<global::Mu.Modelling.State.Revision>("{\"InitiatedAt\":\"{{returnedAtText}}\",\"Number\":{{expectedReturnedRevision}}}");

                        return global::System.Threading.Tasks.Task.FromResult(intent.Yields<global::Mu.Modelling.State.Revision>(revision));
                    }
                }
            }
            """;
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unitName), unitNamespace);
        HostingProject feature = await CompileHostingProject(transitionSource, featureNamespace, OutputKind.ConsoleApplication, "Definitions.cs", domain.Reference);
        await using WebApplication application = InvokeHostingBuild(feature, featureNamespace, featureName, CreateWebApiBuilder(featureName));
        await application.StartAsync();
        string address = GetHostingAddress(application);
        WebApplicationBuilder consumerBuilder = CreateWebApiRemoteBuilder(featureName, address);
        await using WebApplication consumer = consumerBuilder.BuildMu(out Container container);
        _ = InvokeModeRegistration(feature.Assembly, featureNamespace, container, consumer.Configuration, typeof(IConfiguration));
        _ = container.RegisterDefaults(consumer.Configuration);
        var expectedIdentity = Guid.Parse(requestIdentityText);
        var expectedTargetIdentity = Guid.Parse(targetIdentityText);
        DateTimeOffset expectedProposed = DateTimeOffset.Parse(proposedText, CultureInfo.InvariantCulture);
        DateTimeOffset expectedReturnedAt = DateTimeOffset.Parse(returnedAtText, CultureInfo.InvariantCulture);
        ConstructorInfo constructor = typeof(Reference<Guid>).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, binder: default, [typeof(Guid), typeof(ulong)], modifiers: default)!;
        var target = (Reference<Guid>)constructor.Invoke([expectedTargetIdentity, expectedTargetRevision]);
        Type requestType = feature.Assembly.GetType($"{featureNamespace}.{featureName}", throwOnError: true)!;
        Type contract = feature.Assembly.GetType($"{featureNamespace}.I{featureName}Service", throwOnError: true)!;
        object request = Activator.CreateInstance(requestType)!;
        requestType.GetProperty("Name")!.SetValue(request, updatedName);
        requestType.GetProperty("Identity")!.SetValue(request, expectedIdentity);
        requestType.GetProperty("Proposed")!.SetValue(request, expectedProposed);
        requestType.GetProperty(targetName)!.SetValue(request, target);

        // Act
        Result<Revision> result;

        using (DependencyScope scope = AsyncScopedLifestyle.BeginScope(container))
        {
            object client = container.GetInstance(contract);
            var pending = (Task<Result<Revision>>)contract.GetMethod(featureName)!.Invoke(client, [request, CancellationToken.None])!;
            result = await pending;
        }

        Type handler = feature.Assembly.GetType($"{featureNamespace}.Handler", throwOnError: true)!;
        object received = handler.GetProperty("Received")!.GetValue(default)!;
        var receivedTarget = (Reference<Guid>)requestType.GetProperty(targetName)!.GetValue(received)!;
        await application.StopAsync();

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsTrue();
        _ = await Assert.That(result.Value.Number).IsEqualTo(expectedReturnedRevision);
        _ = await Assert.That(result.Value.InitiatedAt).IsEqualTo(expectedReturnedAt);
        _ = await Assert.That(receivedTarget.Identity).IsEqualTo(expectedTargetIdentity);
        _ = await Assert.That(receivedTarget.Revision).IsEqualTo(expectedTargetRevision);
        _ = await Assert.That(requestType.GetProperty("Name")!.GetValue(received)).IsEqualTo(updatedName);
        _ = await Assert.That(requestType.GetProperty("Identity")!.GetValue(received)).IsEqualTo(expectedIdentity);
        _ = await Assert.That(requestType.GetProperty("Proposed")!.GetValue(received)).IsEqualTo(expectedProposed);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAnExistingWebApiServiceOrClientThenOnlyItsMatchingImplementationIsPreserved(bool isService)
    {
        // Arrange
        const string featureName = "Open";
        string unitName = isService ? "AccountWebApiCustomService" : "AccountWebApiCustomClient";
        string unitNamespace = $"{HostingAreaNamespace}.{unitName}";
        string featureNamespace = $"{unitNamespace}.{featureName}";
        string kind = isService ? "Service" : "Client";
        string contract = isService ? string.Empty : $": I{featureName}Service";
        string context = isService ? "global::Microsoft.AspNetCore.Http.HttpContext context" : "global::System.Threading.CancellationToken cancellationToken";
        string source = CreateHostingFeatureSource(unitNamespace, featureName) + $$"""

            namespace {{featureNamespace}}
            {
                public sealed partial class {{featureName}}Service
                {
                    public static partial class WebApi
                    {
                        public sealed class {{kind}} {{contract}}
                        {
                            public {{kind}}(global::System.Net.Http.HttpClient client, global::Mu.Communications.Tracing.IScribe scribe)
                            {
                            }

                            public global::System.Threading.Tasks.Task<global::Mu.Result<global::System.Guid>> {{featureName}}(
                                {{featureName}} request,
                                {{context}})
                            {
                                return global::System.Threading.Tasks.Task.FromResult<global::Mu.Result<global::System.Guid>>(global::System.Guid.NewGuid());
                            }
                        }
                    }
                }
            }
            """;
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unitName), unitNamespace);

        // Act
        HostingProject feature = await CompileHostingProject(source, featureNamespace, OutputKind.DynamicallyLinkedLibrary, "Definitions.cs", domain.Reference);
        GeneratorRunResult repeated = CSharpGeneratorDriver.Create(new ModelGenerator()).RunGenerators(feature.Compilation).GetRunResult().Results.Single();

        // Assert
        _ = await Assert.That(feature.Result.GeneratedSources.Any(definition => definition.HintName == $"{featureNamespace}.{featureName}Service.WebApi.Service.g.cs")).IsEqualTo(!isService);
        _ = await Assert.That(feature.Result.GeneratedSources.Any(definition => definition.HintName == $"{featureNamespace}.{featureName}Service.WebApi.Client.g.cs")).IsEqualTo(isService);
        _ = await Assert.That(repeated.Diagnostics).IsEmpty();
        _ = await Assert.That(repeated.GeneratedSources).IsEmpty();
    }

    private static WebApplicationBuilder CreateWebApiBuilder(params string[] featureNames)
    {
        const string dynamicPort = "0";
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        var values = new Dictionary<string, string?>();

        foreach (string featureName in featureNames)
        {
            values[$"{featureName}Options:Hosted:Ipc"] = nameof(IpcType.WebApi);
            values[$"{featureName}Options:Hosted:WebApi:Port"] = dynamicPort;
        }

        _ = builder.Configuration.AddInMemoryCollection(values);

        return builder;
    }

    private static string CreateWebApiFeatureSource(string unitNamespace, string featureName)
    {
        string unitName = unitNamespace.Split('.')[^1];

        return CreateHostingFeatureSource(unitNamespace, featureName) + $$"""

            namespace {{unitNamespace}}.{{featureName}}
            {
                public sealed class NameInvariant
                    : global::Mu.Modelling.Integrity.IInvariant<global::{{unitNamespace}}.{{unitName}}, {{featureName}}>
                {
                    public static int Executions { get; private set; }

                    public async global::System.Collections.Generic.IAsyncEnumerable<global::System.ComponentModel.DataAnnotations.ValidationResult> Enforce(
                        global::{{unitNamespace}}.{{unitName}} aggregate,
                        {{featureName}} mutation,
                        [global::System.Runtime.CompilerServices.EnumeratorCancellation] global::System.Threading.CancellationToken cancellationToken)
                    {
                        Executions++;
                        await global::System.Threading.Tasks.Task.CompletedTask;

                        if (global::System.String.IsNullOrEmpty(mutation.Name))
                        {
                            yield return new global::System.ComponentModel.DataAnnotations.ValidationResult("{{WebApiNameFailure}}", [nameof(mutation.Name)]);
                        }
                    }
                }
            }
            """;
    }

    private static WebApplicationBuilder CreateWebApiRemoteBuilder(string featureName, string address)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{featureName}Options:Mode"] = nameof(ModeType.Remote),
            [$"{featureName}Options:Remote:Ipc"] = nameof(IpcType.WebApi),
            [$"{featureName}Options:Remote:WebApi:Address"] = address,
        });

        return builder;
    }

    private static string[] GetWebApiRoutes(WebApplication application)
    {
        return ((IEndpointRouteBuilder)application).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("POST") == true)
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .ToArray();
    }

    private static async Task<(Result<Guid> Result, Guid Identity)> SendWebApiCreation(HostingProject feature, string featureNamespace, string featureName, Container container, string payload, CancellationToken cancellationToken = default)
    {
        Type requestType = feature.Assembly.GetType($"{featureNamespace}.{featureName}", throwOnError: true)!;
        Type contract = feature.Assembly.GetType($"{featureNamespace}.I{featureName}Service", throwOnError: true)!;
        object request = Activator.CreateInstance(requestType)!;
        requestType.GetProperty("Name")!.SetValue(request, payload);
        var identity = (Guid)requestType.GetProperty("Identity")!.GetValue(request)!;
        using DependencyScope scope = AsyncScopedLifestyle.BeginScope(container);
        object client = container.GetInstance(contract);
        var pending = (Task<Result<Guid>>)contract.GetMethod(featureName)!.Invoke(client, [request, cancellationToken])!;

        return (await pending, identity);
    }

    private sealed class WebApiTrackingHandler : DelegatingHandler
    {
        private readonly string _headerName;

        public WebApiTrackingHandler(string headerName)
        {
            _headerName = headerName;
        }

        public TaskCompletionSource Delayed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<string> Headers { get; } = [];

        public bool WaitForCancellation { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Headers.Add(request.Headers.GetValues(_headerName).Single());

            if (WaitForCancellation)
            {
                Delayed.SetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}