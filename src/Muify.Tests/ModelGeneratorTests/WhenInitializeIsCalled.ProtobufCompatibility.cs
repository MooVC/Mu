namespace Muify.ModelGeneratorTests;

using System.Reflection;
using System.Runtime.Loader;
using Microsoft.AspNetCore.Builder;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Extensions.Configuration;
using Mu;
using Mu.Composition;
using Mu.Configuration;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using ProtoBuf.Meta;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using DependencyScope = SimpleInjector.Scope;

public sealed partial class WhenInitializeIsCalled
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAnOptionalFieldBeforeAnExistingFieldThenOldAndNewGrpcPeersPreserveTheTransition(bool useNewClient)
    {
        // Arrange
        const string featureName = "Rename";
        const string updatedName = "Savings";
        const string email = "owner@example.test";
        const ulong expectedRevision = 17;
        const ulong returnedRevision = 18;
        string unitName = useNewClient ? "AccountNewClient" : "AccountNewServer";
        string unitNamespace = $"{HostingAreaNamespace}.{unitName}";
        string featureNamespace = $"{unitNamespace}.{featureName}";
        string requestName = $"{featureNamespace}.{featureName}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unitName), unitNamespace);

        HostingProject previous = await CompileHostingProject(
            CreateRenameSource(featureNamespace, includeEmail: false),
            featureNamespace,
            OutputKind.DynamicallyLinkedLibrary,
            "Definitions.cs",
            domain.Reference);

        HostingProject current = await CompileUpdatedRename(featureNamespace, requestName, domain.Reference, previous.Result);
        HostingProject client = useNewClient ? current : previous;
        HostingProject server = useNewClient ? previous : current;
        await using WebApplication application = InvokeHostingBuild(server, featureNamespace, featureName, CreateHostingBuilder(featureName));
        await application.StartAsync();
        WebApplicationBuilder builder = WebApplication.CreateBuilder();

        _ = builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{featureName}:Mode"] = nameof(ModeType.Remote),
            [$"{featureName}:Remote:Grpc:Address"] = GetHostingAddress(application),
        });

        await using WebApplication consumer = InvokeHostingBuild(client, featureNamespace, featureName, builder);
        Container container = consumer.GetMuContainer()!;
        Type requestType = client.Assembly.GetType(requestName, throwOnError: true)!;
        Type service = client.Assembly.GetType($"{featureNamespace}.IRenameService", throwOnError: true)!;
        var target = new Reference<Guid>(Guid.NewGuid(), expectedRevision);
        var request = (UseCase)Activator.CreateInstance(requestType)!;
        requestType.GetProperty("Name")!.SetValue(request, updatedName);
        requestType.GetProperty("Target")!.SetValue(request, target);

        if (useNewClient)
        {
            requestType.GetProperty("Email")!.SetValue(request, email);
        }

        // Act
        Result<Revision> result;

        using (DependencyScope scope = AsyncScopedLifestyle.BeginScope(container))
        {
            object remote = container.GetInstance(service);
            var pending = (Task<Result<Revision>>)service.GetMethod(featureName)!.Invoke(remote, [request, CancellationToken.None])!;
            result = await pending;
        }

        Type handler = server.Assembly.GetType($"{featureNamespace}.Handler", throwOnError: true)!;
        var received = (UseCase)handler.GetProperty("Received")!.GetValue(default)!;
        Type receivedType = received.GetType();
        await application.StopAsync();

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsTrue();
        _ = await Assert.That(result.Value.Number).IsEqualTo(returnedRevision);
        _ = await Assert.That(result.Value.InitiatedAt).IsEqualTo(request.Proposed);
        _ = await Assert.That(received.Identity).IsEqualTo(request.Identity);
        _ = await Assert.That(received.Proposed).IsEqualTo(request.Proposed);
        _ = await Assert.That(receivedType.GetProperty("Name")!.GetValue(received)).IsEqualTo(updatedName);
        _ = await Assert.That(receivedType.GetProperty("Target")!.GetValue(received)).IsEqualTo(target);

        if (!useNewClient)
        {
            _ = await Assert.That(receivedType.GetProperty("Email")!.GetValue(received)).IsNull();
        }

        Type original = previous.Assembly.GetType(requestName, throwOnError: true)!;
        Type updated = current.Assembly.GetType(requestName, throwOnError: true)!;
        (int Tag, string Name)[] legacyFields = [(1, "Identity"), (2, "Proposed"), (4, "Name"), (5, "Target")];

        _ = await Assert.That(RuntimeTypeModel.Default[original].GetFields().Select(field => (Tag: field.FieldNumber, field.Name)))
            .IsEquivalentTo(legacyFields);

        _ = await Assert.That(RuntimeTypeModel.Default[updated].GetFields().Select(field => (Tag: field.FieldNumber, field.Name)))
            .IsEquivalentTo(legacyFields.Append((6, "Email")));
    }

    private static async Task<HostingProject> CompileUpdatedRename(
        string featureNamespace,
        string requestName,
        MetadataReference domain,
        GeneratorRunResult previous)
    {
        string binderHint = $"{requestName}.Binder.g.cs";
        GeneratedSourceResult binder = await Assert.That(previous.GeneratedSources.Where(source => source.HintName == binderHint)).HasSingleItem();

        // Copy the original binder into a partial declaration and append the new field.
        string updated = binder.SourceText.ToString().Replace(
            "return model;",
            "meta.Add(6, nameof(Email));\n        return model;",
            StringComparison.Ordinal);

        var compilation = CSharpCompilation.Create(
            featureNamespace,
            [
                CSharpSyntaxTree.ParseText(CreateRenameSource(featureNamespace, includeEmail: true), path: "Definitions.cs"),
                CSharpSyntaxTree.ParseText(updated, path: "Rename.Binder.cs"),
            ],
            _references.Append(domain),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ModelGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out _);
        GeneratorRunResult result = driver.GetRunResult().Results.Single();
        _ = await Assert.That(result.Diagnostics).IsEmpty();
        _ = await Assert.That(result.GeneratedSources.Any(source => source.HintName == binderHint)).IsFalse();

        // Load both versions into the same process without changing the generated gRPC service name.
        generated = generated.WithAssemblyName($"{featureNamespace}.Updated");
        using var stream = new MemoryStream();
        EmitResult emitted = generated.Emit(stream);
        _ = await Assert.That(emitted.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)).IsEmpty();
        stream.Position = 0;
        Assembly assembly = AssemblyLoadContext.Default.LoadFromStream(stream);

        return new HostingProject(assembly, generated, result, MetadataReference.CreateFromImage(stream.ToArray()));
    }

    private static string CreateRenameSource(string featureNamespace, bool includeEmail)
    {
        string email = includeEmail ? "public string? Email { get; init; }" : string.Empty;

        return $$"""
            #nullable enable
            namespace Muify.Service
            {
                public sealed class TransitionalAttribute<TFact> : System.Attribute;
            }

            namespace {{featureNamespace}}
            {
                using System.Threading;
                using System.Threading.Tasks;
                using Microsoft.Extensions.Configuration;
                using Mu.Communications.Mediation;
                using Mu.Communications.Messaging;
                using Mu.Composition;
                using Mu.Modelling.State;
                using SimpleInjector;

                [Muify.Service.Transitional<Renamed>]
                public sealed partial record Rename
                {
                    {{email}}
                    public string Name { get; init; } = string.Empty;
                }

                public sealed class Handler : IHandler<Rename, Revision>, IRegistrar
                {
                    public static Rename Received { get; private set; } = new();

                    static void IRegistrar.Register(IConfiguration configuration, Container container)
                    {
                        container.Register<IHandler<Rename, Revision>, Handler>(Lifestyle.Scoped);
                    }

                    public Task<Outcome<Revision>> Handle(Intent<Rename> intent, CancellationToken cancellationToken)
                    {
                        Received = intent.UseCase;
                        var revision = new Revision(Received.Proposed, Received.Target.Revision + 1);

                        return Task.FromResult(intent.Yields<Revision>(revision));
                    }
                }
            }
            """;
    }
}