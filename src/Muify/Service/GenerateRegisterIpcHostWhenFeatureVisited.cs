namespace Muify.Service
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis.CSharp;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Configuration;
    using static Muify.Service.GenerateRegisterIpcHostWhenFeatureVisited_Resources;

    /// <summary>
    /// Generates registrations for the configured transport and its scoped feature endpoint.
    /// </summary>
    internal sealed class GenerateRegisterIpcHostWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            if (!GenerateRegisterModeWhenFeatureVisited.CanGenerate(feature) || feature._Value.Metadata.HasIpcHostRegistration)
            {
                yield break;
            }

            Symbol options = GenerateRegisterModeWhenFeatureVisited.GetOptionsSymbol(feature);
            string defaults = GenerateRegisterModeWhenFeatureVisited.GetDefaultOptions(feature);
            Symbol extensions = (Name: "ContainerExtensions", Qualifier: feature.Namespace);

            Snippet configuration = Snippet.From(
                Configuration.Options,
                GuardClause.NotNull("container", ObserveContainerRequired),
                GuardClause.NotNull("configuration", ObserveConfigurationRequired),
                Snippet.Blank,
                $"var options = global::Microsoft.Extensions.Configuration.ConfigurationBinder.Get<{Render(options)}>(",
                $"    global::Mu.Configuration.IConfigurationExtensions.GetSection<{Render(options)}>(configuration)) ?? {defaults};",
                Snippet.Blank,
                $"return {Render(extensions)}.RegisterIpcHost(container, options.Hosted);")
                .Block(Configuration.Options, "public global::SimpleInjector.Container RegisterIpcHost(global::Microsoft.Extensions.Configuration.IConfiguration configuration)");

            Snippet registration = Snippet.From(
                Configuration.Options,
                GuardClause.NotNull("container", ObserveContainerRequired),
                "options ??= new global::Mu.Configuration.Hosted();",
                Snippet.Blank,
                GetRegistration(feature, "Grpc"),
                Snippet.Blank,
                GetRegistration(feature, "WebApi"),
                Snippet.Blank,
                $"throw new global::System.NotSupportedException({SymbolDisplay.FormatLiteral(ObserveIpcNotSupported, quote: true)});")
                .Block(Configuration.Options, "public global::SimpleInjector.Container RegisterIpcHost(global::Mu.Configuration.Hosted? options = default)");

            yield return GenerateRegisterModeWhenFeatureVisited.CreateExtension(
                feature,
                "RegisterIpcHost",
                Snippet.From(Configuration.Options, configuration, Snippet.Blank, registration));
        }

        private static Snippet GetRegistration(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature, string transport)
        {
            Symbol service = ($"{feature._Value.Name}Service.{transport}.Service", feature.Namespace);

            return Snippet.From(
                Configuration.Options,
                $"container.Register<{Render(service)}>({Render(LifeStyles.Scoped)});",
                Snippet.Blank,
                "container.RegisterConditional(",
                "    typeof(global::Mu.Communications.Mediation.IMediator),",
                "    _ => typeof(global::Mu.Communications.Mediation.InMemoryMediator),",
                $"    {Render(LifeStyles.Scoped)},",
                $"    context => !context.Handled && context.HasConsumer && context.Consumer.ImplementationType == typeof({Render(service)}));",
                Snippet.Blank,
                $"return global::Mu.Communications.Ipc.{transport}.Composition.ContainerExtensions.Register{transport}Host<{Render(service)}>(container, options.{transport});")
                .Block(Configuration.Options, $"if (options.Ipc == global::Mu.Configuration.IpcType.{transport})");
        }
    }
}