namespace Muify.ModelGeneratorTests;

using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.CodeAnalysis;
using Muify.Hosting;

public sealed partial class WhenInitializeIsCalled
{
    private const string GuardFeatureNamespace = $"{GuardDomainNamespace}.Open";

    private const string GuardHostNamespace = $"{GuardDomainNamespace}.Host";

    private static readonly Lazy<Task<HostingProject>> _guardFeature = new(CompileGuardFeature);

    private static readonly Lazy<Task<HostingProject>> _guardHost = new(CompileGuardHost);

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenANullBuilderThenTheGeneratedBuildExtensionIdentifiesTheBuilder(bool host)
    {
        // Arrange
        const string parameter = "builder";
        HostingProject project = await (host ? _guardHost : _guardFeature).Value;
        string qualifier = host ? GuardHostNamespace : GuardFeatureNamespace;
        string name = host ? GuardDomainName : "Open";

        // Act
        Exception? failure = CaptureBuildFailure(() => _ = InvokeHostingBuild(project, qualifier, name, default!));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(parameter);
    }

    [Test]
    public async Task GivenANullApplicationThenTheGeneratedHostIdentifiesTheApplication()
    {
        // Arrange
        const string parameter = "app";
        HostingProject host = await _guardHost.Value;

        // Act
        Exception? failure = CaptureBuildFailure(() => _ = InvokeFeatureBuild(host.Assembly, GuardHostNamespace, GuardDomainName, default!));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo(parameter);
    }

    [Test]
    public async Task GivenAnUncomposedApplicationThenTheGeneratedHostRejectsItBeforeBuildingFeatures()
    {
        // Arrange
        const string expected = "Mu must be added before building the host.";
        HostingProject host = await _guardHost.Value;
        await using WebApplication application = WebApplication.CreateBuilder().Build();

        // Act
        Exception? failure = CaptureBuildFailure(() => _ = InvokeFeatureBuild(host.Assembly, GuardHostNamespace, GuardDomainName, application));

        // Assert
        _ = await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        _ = await Assert.That(failure!.Message).IsEqualTo(expected);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenANullArgumentArrayThenTheGeneratedProgramRejectsItBeforeStartup(bool host)
    {
        // Arrange
        const string parameter = "args";
        string expectedMessage = GenerateProgramWhenApplicationVisited_Resources.ObserveArgumentsRequired;
        HostingProject project = await (host ? _guardHost : _guardFeature).Value;
        string qualifier = host ? GuardHostNamespace : GuardFeatureNamespace;
        Type program = project.Assembly.GetType($"{qualifier}.Program", throwOnError: true)!;
        MethodInfo main = program.GetMethod("Main")!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => (Task)main.Invoke(default, [default])!);

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(parameter);
        _ = await Assert.That(error!.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    private static async Task<HostingProject> CompileGuardFeature()
    {
        HostingProject domain = await _guardDomain.Value;

        // Prevent a regression in the entry point guard from starting a real server.
        string source = CreateHostingFeatureSource(GuardDomainNamespace, "Open") + $$"""

            namespace {{GuardFeatureNamespace}}
            {
                public static partial class WebApplicationExtensions
                {
                    public static global::Microsoft.AspNetCore.Builder.WebApplication BuildOpen(
                        this global::Microsoft.AspNetCore.Builder.WebApplication app)
                        => throw new global::System.InvalidOperationException();
                }
            }
            """;

        return await CompileHostingProject(source, GuardFeatureNamespace, OutputKind.ConsoleApplication, "Definitions.cs", domain.Reference);
    }

    private static async Task<HostingProject> CompileGuardHost()
    {
        HostingProject domain = await _guardDomain.Value;
        HostingProject feature = await _guardFeature.Value;

        return await CompileHostingProject(
            CreateHostingHostSource(GuardHostNamespace),
            GuardHostNamespace,
            OutputKind.ConsoleApplication,
            "Definitions.cs",
            domain.Reference,
            feature.Reference);
    }
}