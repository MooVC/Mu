namespace Muify.ModelGeneratorTests;

using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Mu.Communications.Ipc.WebApi.Composition;
using Mu.Composition;
using Mu.Configuration;
using Mu.Persistence;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using DependencyScope = SimpleInjector.Scope;

public sealed partial class WhenInitializeIsCalled
{
    [Test]
    [Arguments("", "Open", "Build")]
    [Arguments("", "Open", "RegisterMode")]
    [Arguments("", "Open", "RegisterIpcHost")]
    [Arguments("", "Open", "RegisterIpcClient")]
    [Arguments("CustomOptions", "Custom", "Build")]
    [Arguments("CustomOptions", "Custom", "RegisterMode")]
    [Arguments("CustomOptions", "Custom", "RegisterIpcHost")]
    [Arguments("CustomOptions", "Custom", "RegisterIpcClient")]
    [Arguments("Settings", "Settings", "Build")]
    [Arguments("Settings", "Settings", "RegisterMode")]
    [Arguments("Settings", "Settings", "RegisterIpcHost")]
    [Arguments("Settings", "Settings", "RegisterIpcClient")]
    public async Task GivenGeneratedOrCustomOptionsWhenTheirNamedSectionIsConfiguredThenEveryCompositionEntryPointUsesIt(
        string optionsTypeName,
        string sectionName,
        string entryPoint)
    {
        // Arrange
        const string clientAddress = "http://localhost:50071";
        const string featureName = "Open";
        const string generatedOptionsName = "OpenOptions";
        const long requestLimit = 1024;
        string optionsKind = string.IsNullOrEmpty(optionsTypeName) ? "Generated" : optionsTypeName;
        string unitName = $"VehicleSections{optionsKind}{entryPoint}";
        string featureNamespace = GetModeFeatureNamespace(unitName);
        string source = CreateModeFeatureSource(unitName, hasCustomOptions: !string.IsNullOrEmpty(optionsTypeName));

        if (!string.IsNullOrEmpty(optionsTypeName))
        {
            source = source.Replace("CustomOptions", optionsTypeName, StringComparison.Ordinal);
        }

        Assembly assembly = await CompileRegistrar(source, featureNamespace);
        Type aggregate = assembly.GetType($"{ModeAreaNamespace}.{unitName}.{unitName}", throwOnError: true)!;
        Type service = assembly.GetType($"{featureNamespace}.{featureName}Service+WebApi+Service", throwOnError: true)!;
        Type contract = assembly.GetType($"{featureNamespace}.I{featureName}Service", throwOnError: true)!;
        Type expectedClient = assembly.GetType($"{featureNamespace}.{featureName}Service+WebApi+Client", throwOnError: true)!;

        var settings = new Dictionary<string, string?>
        {
            [$"{sectionName}:Hosted:Ipc"] = nameof(IpcType.WebApi),
            [$"{sectionName}:Hosted:WebApi:MaxRequestBodySize"] = requestLimit.ToString(CultureInfo.InvariantCulture),
            [$"{sectionName}:Hosted:WebApi:Port"] = "0",
            [$"{sectionName}:Remote:Ipc"] = nameof(IpcType.WebApi),
            [$"{sectionName}:Remote:WebApi:Address"] = clientAddress,
        };

        string legacySection = string.IsNullOrEmpty(optionsTypeName) ? generatedOptionsName : optionsTypeName;

        if (legacySection != sectionName)
        {
            settings[$"{legacySection}:Hosted:Ipc"] = nameof(IpcType.None);
            settings[$"{legacySection}:Remote:Ipc"] = nameof(IpcType.None);
        }

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.Configuration.AddInMemoryCollection(settings);
        await using WebApplication application = builder.BuildMu(out Container container);
        container.Options.EnableAutoVerification = false;
        Type store = typeof(IWriteStore<,>).MakeGenericType(aggregate, typeof(Guid));
        container.RegisterInstance(store, Substitute.For([store], []));
        IHttpClientFactory clients = Substitute.For<IHttpClientFactory>();
        HttpClient? configuredClient = default;
        _ = clients.CreateClient(contract.FullName!).Returns(_ => configuredClient = new HttpClient());
        container.RegisterInstance(clients);

        // Act
        object result;

        if (entryPoint == "Build")
        {
            result = InvokeFeatureBuild(assembly, featureNamespace, featureName, application);
        }
        else
        {
            Type extensions = assembly.GetType($"{featureNamespace}.ContainerExtensions", throwOnError: true)!;
            MethodInfo registration = extensions.GetMethod(entryPoint, [typeof(Container), typeof(IConfiguration)])!;
            result = registration.Invoke(default, [container, application.Configuration])!;
        }

        // Assert
        if (entryPoint == "RegisterIpcClient")
        {
            using DependencyScope scope = AsyncScopedLifestyle.BeginScope(container);
            object client = container.GetInstance(contract);
            _ = await Assert.That(client.GetType()).IsEqualTo(expectedClient);
            _ = await Assert.That(configuredClient!.BaseAddress).IsEqualTo(new Uri(clientAddress));
            _ = clients.Received(1).CreateClient(contract.FullName!);
        }
        else
        {
            Type optionsType = typeof(WebApiServiceOptions<>).MakeGenericType(service);
            Type optionsContract = typeof(IOptions<>).MakeGenericType(optionsType);
            object configured = container.GetInstance(optionsContract);
            object options = optionsContract.GetProperty(nameof(IOptions<object>.Value))!.GetValue(configured)!;
            _ = await Assert.That((long?)optionsType.GetProperty(nameof(WebApiServiceOptions<object>.MaxRequestBodySize))!.GetValue(options)).IsEqualTo(requestLimit);
        }

        _ = await Assert.That(result).IsSameReferenceAs(entryPoint == "Build" ? application : (object)container);
    }
}