namespace Muify.Service
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis.CSharp;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Configuration;
    using static Muify.Service.GenerateRegisterModeWhenFeatureVisited_Resources;

    /// <summary>
    /// Generates container extensions that select hosted or remote execution for a feature.
    /// </summary>
    internal sealed class GenerateRegisterModeWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            if (feature._Value.Metadata.HasModeRegistration || !CanGenerate(feature))
            {
                yield break;
            }

            string options = Render(GetOptionsSymbol(feature));
            string defaults = GetDefaultOptions(feature);
            Symbol extensions = (Name: "ContainerExtensions", Qualifier: feature.Namespace);

            Snippet configuration = Snippet
                .From(
                    Configuration.Options,
                    GuardClause.NotNull("container", ObserveContainerRequired),
                    GuardClause.NotNull("configuration", ObserveConfigurationRequired),
                    Snippet.Blank,
                    $"var options = global::Microsoft.Extensions.Configuration.ConfigurationBinder.Get<{options}>(global::Mu.Configuration.IConfigurationExtensions.GetSection<{options}>(configuration)) ?? {defaults};",
                    Snippet.Blank,
                    $"return {Render(extensions)}.RegisterMode(container, options);")
                .Block(Configuration.Options, "public global::SimpleInjector.Container RegisterMode(global::Microsoft.Extensions.Configuration.IConfiguration configuration)");

            Snippet hosted = GetRegistrations(feature)
                .Append(Configuration.Options, $"_ = {Render(extensions)}.RegisterIpcHost(container, options.Hosted);")
                .Block(Configuration.Options, "if (options.Mode == global::Mu.Configuration.ModeType.Hosted)");

            Snippet remote = Snippet
                .From(Configuration.Options, $"_ = {Render(extensions)}.RegisterIpcClient(container, options.Remote);")
                .Block(Configuration.Options, "else if (options.Mode == global::Mu.Configuration.ModeType.Remote)");

            Snippet unsupported = Snippet
                .From(Configuration.Options, $"throw new global::System.NotSupportedException({SymbolDisplay.FormatLiteral(ObserveModeNotSupported, quote: true)});")
                .Block(Configuration.Options, "else");

            Snippet mode = Snippet
                .From(
                    Configuration.Options,
                    GuardClause.NotNull("container", ObserveContainerRequired),
                    $"options ??= {defaults};",
                    Snippet.Blank,
                    hosted,
                    remote,
                    unsupported,
                    Snippet.Blank,
                    "return container;")
                .Block(Configuration.Options, "public global::SimpleInjector.Container RegisterMode(global::Mu.Configuration.Options? options = default)");

            var body = Snippet.From(Configuration.Options, configuration, Snippet.Blank, mode);

            yield return CreateExtension(feature, "RegisterMode", body);
        }

        /// <summary>
        /// Checks whether the feature node supports generated mode registration.
        /// </summary>
        /// <param name="feature">The feature node with its unit and namespace context.</param>
        /// <returns>Whether the feature is in scope and its options can be used for registration.</returns>
        internal static bool CanGenerate(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            return CanGenerate(feature._Value);
        }

        /// <summary>
        /// Checks whether a feature has accessible options suitable for registration.
        /// </summary>
        /// <param name="feature">The feature definition and its options metadata.</param>
        /// <returns>Whether the generator can emit registration methods for the feature.</returns>
        internal static bool CanGenerate(Feature feature)
        {
            Poco options = feature.Metadata.Options;

            return !feature.Metadata.IsOutOfScope
                && options.IsAccessible
                && CanUseOptions(options);
        }

        /// <summary>
        /// Wraps a registration method in a container extension block.
        /// </summary>
        /// <param name="feature">The feature node with its unit and namespace context.</param>
        /// <param name="method">The method name used in the source hint.</param>
        /// <param name="body">The registration method declaration and body.</param>
        /// <returns>The container extension source for this feature.</returns>
        internal static File CreateExtension(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature, string method, Snippet body)
        {
            Snippet content = body
                .Block(Configuration.Options, "extension(global::SimpleInjector.Container container)")
                .Block(Configuration.Options, "public static partial class ContainerExtensions")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(Configuration.Options, $"namespace {feature.Namespace};")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(Configuration.Options, "#nullable enable");

            return new File(content, $"{feature.Namespace}.ContainerExtensions.{method}");
        }

        /// <summary>
        /// Resolves the feature options type.
        /// </summary>
        /// <param name="feature">The feature node with its unit and namespace context.</param>
        /// <returns>The declared options symbol or the conventional generated options symbol.</returns>
        internal static Symbol GetOptionsSymbol(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            Poco options = feature._Value.Metadata.Options;

            return options.IsUndefined
                ? (Symbol)(Name: $"{feature._Value.Name}Options", Qualifier: feature.Namespace)
                : (Symbol)options.Qualification;
        }

        /// <summary>
        /// Renders the expression that supplies default options.
        /// </summary>
        /// <param name="feature">The feature node with its unit and namespace context.</param>
        /// <returns>A construction expression for the feature options when possible, otherwise for the base options type.</returns>
        internal static string GetDefaultOptions(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            Symbol options = feature._Value.Metadata.Options.HasParameterlessConstructor
                ? GetOptionsSymbol(feature)
                : (Symbol)(Name: "Options", Qualifier: "Mu.Configuration");

            return $"new {Render(options)}()";
        }

        private static void ApplyCollections(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature, List<string> registrations)
        {
            Symbol aggregate = (feature.Features.Unit._Value.Name, feature.Features.Unit.Namespace);
            Symbol request = (feature._Value.Name, feature.Namespace);
            Symbol fact = (feature._Value.Mutational.Fact, feature.Namespace);

            Symbol invariants = Symbol.Undefined
                .Named((Name: "IInvariant", Qualifier: "Mu.Modelling.Integrity"))
                .WithArguments(aggregate)
                .WithArguments(request);

            Symbol transforms = Symbol.Undefined
                .Named((Name: "ITransform", Qualifier: "Mu.Modelling.Services"))
                .WithArguments(aggregate)
                .WithArguments(fact);

            IEnumerable<Qualification> implementations = feature._Value.Metadata.Transforms.IsDefaultOrEmpty
                ? new Qualification[] { (Name: "Transform", Qualifier: feature.Namespace) }
                : feature._Value.Metadata.Transforms.AsEnumerable();

            registrations.Add(GetCollectionRegistration(invariants, feature._Value.Metadata.Invariants));
            registrations.Add(GetCollectionRegistration(transforms, implementations));
        }

        private static void ApplyPolicies(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature, List<string> registrations)
        {
            if (feature._Value.Metadata.Policies.IsDefaultOrEmpty)
            {
                return;
            }

            Symbol aggregate = (feature.Features.Unit._Value.Name, feature.Features.Unit.Namespace);
            Symbol identity = feature.Features.Unit._Value.Identity.GetSymbol(feature.Features.Unit.Namespace);
            Symbol fact = (feature._Value.Mutational.Fact, feature.Namespace);
            Symbol extensions = (Name: "ContainerExtensions", Qualifier: "Mu.Communications.PubSub.Composition");
            string types = $"{Render(aggregate)}, {Render(identity)}, {Render(fact)}";

            foreach (Qualification policy in feature._Value.Metadata.Policies)
            {
                registrations.Add($"_ = {Render(extensions)}.RegisterPolicy<{types}, {Render((Symbol)policy)}>(container);");
            }
        }

        private static bool CanExtendOptions(Poco options)
        {
            return options.IsPartial
                && !options.HasBase
                && options.Characteristics.IsClass
                && options.Characteristics.IsRecord;
        }

        private static bool CanUseOptions(Poco options)
        {
            return options.IsUndefined
                || options.HasOptionsBase
                || CanExtendOptions(options);
        }

        private static string DefineMutationalHandlerRegistration(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            Qualification DefineMutationalResult()
            {
                return feature._Value.Mutational.Type.IsCreational
                    ? feature.Features.Unit._Value.Identity.GetSymbol(feature.Features.Unit.Namespace).Name
                    : (Name: "Revision", Qualifier: "Mu.Modelling.State");
            }

            Symbol DefineUseCase(Symbol usecase)
            {
                return usecase.Named((feature._Value.Name, feature.Namespace));
            }

            Symbol DefineResult(Symbol outcome)
            {
                Qualification result = feature._Value.Type.IsMutational && feature._Value.Results.Length == 0
                    ? DefineMutationalResult()
                    : (Name: $"{feature._Value.Name}.Result", Qualifier: feature.Namespace);

                return outcome.Named(result);
            }

            Symbol contract = Symbol.Undefined
                .Named((Name: "IHandler", Qualifier: "Mu.Communications.Mediation"))
                .WithArguments(DefineUseCase)
                .WithArguments(DefineResult);

            Symbol service = Symbol.Undefined
                .Named((Name: "ServiceHandler", Qualifier: "Mu.Communications.Mediation"))
                .WithArguments(DefineUseCase)
                .WithArguments(DefineResult);

            return GetRegistration(contract, service);
        }

        private static string DefineMutationalRootRegistration(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            Symbol aggregate = (feature.Features.Unit._Value.Name, feature.Features.Unit.Namespace);
            Symbol request = (feature._Value.Name, feature.Namespace);
            Symbol fact = (feature._Value.Mutational.Fact, feature.Namespace);

            Symbol contract = Symbol.Undefined
                .Named((Name: "IRoot", Qualifier: "Mu.Modelling.Services"))
                .WithArguments(aggregate, request);

            Symbol implementation = feature._Value.Metadata.Root.IsUnnamed
                ? Symbol.Undefined
                    .Named((Name: "Root", Qualifier: "Mu.Modelling.Services"))
                    .WithArguments(aggregate, fact, request)
                : (Symbol)feature._Value.Metadata.Root;

            return GetRegistration(contract, implementation);
        }

        private static string DefineMutationalServiceRegistration(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature, List<string> allocatorRegistrations)
        {
            Unit unit = feature.Features.Unit._Value;
            Symbol identity = unit.Identity.GetSymbol(feature.Features.Unit.Namespace);

            Symbol result = feature._Value.Mutational.Type.IsCreational
                ? identity
                : (Symbol)(Name: "Revision", Qualifier: "Mu.Modelling.State");

            Symbol contract = Symbol.Undefined
                .Named((Name: "IService", Qualifier: "Mu.Modelling.Services"))
                .WithArguments(usecase => usecase.Named((feature._Value.Name, feature.Namespace)))
                .WithArguments(result);

            Symbol service = Symbol.Undefined
                .Named(qualification => qualification
                    .From("Mu.Modelling.Services")
                    .ForkOn(
                        _ => feature._Value.Mutational.Type.IsCreational,
                        @true: creational => creational.KnownAs("CreationalService"),
                        @false: transitional => transitional.KnownAs("TransitionalService")))
                .WithArguments(aggregate => aggregate.Named((feature.Features.Unit._Value.Name, feature.Features.Unit.Namespace)))
                .WithArguments(identity)
                .WithArguments(usecase => usecase.Named((feature._Value.Name, feature.Namespace)));

            if (ShouldRegisterGuidAllocator(feature._Value, unit))
            {
                Symbol allocator = Symbol.Undefined
                    .Named((Name: "IAllocator", Qualifier: "Mu.Modelling.Services"))
                    .WithArguments(identity);

                Symbol implementation = (Name: "GuidAllocator", Qualifier: "Mu.Modelling.Services");
                string predicate = $"context => !context.Handled && context.HasConsumer && context.Consumer.ImplementationType == typeof({Render(service)})";

                allocatorRegistrations.Add($"container.RegisterConditional<{Render(allocator)}, {Render(implementation)}>({Render(LifeStyles.Scoped)}, {predicate});");
            }

            return GetRegistration(contract, service);
        }

        private static string GetCollectionRegistration(Symbol contract, IEnumerable<Qualification> implementations)
        {
            string[] types = implementations
                .Distinct()
                .OrderBy(implementation => implementation.ToString(), StringComparer.Ordinal)
                .Select(implementation => $"typeof({Render((Symbol)implementation)})")
                .ToArray();

            Symbol array = (Name: "Array", Qualifier: "System");
            Symbol type = (Name: "Type", Qualifier: "System");

            string collection = types.Length == 0
                ? $"{Render(array)}.Empty<{Render(type)}>()"
                : $"new[] {{ {string.Join(", ", types)} }}";

            return $"container.Collection.Register<{Render(contract)}>({collection}, {Render(LifeStyles.Scoped)});";
        }

        private static string GetRegistration(Symbol contract, Symbol service)
        {
            return $"container.Register<{Render(contract)}, {Render(service)}>({Render(LifeStyles.Scoped)});";
        }

        private static Snippet GetRegistrations(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            var registrations = new List<string>();
            var allocatorRegistrations = new List<string>();

            if (ShouldRegisterDefaultHandler(feature._Value))
            {
                registrations.Add(DefineMutationalHandlerRegistration(feature));

                if (ShouldRegisterDefaultService(feature._Value))
                {
                    registrations.Add(DefineMutationalServiceRegistration(feature, allocatorRegistrations));
                }
            }

            registrations.AddRange(allocatorRegistrations);

            if (feature._Value.Type.IsMutational)
            {
                ApplyCollections(feature, registrations);
                registrations.Add(DefineMutationalRootRegistration(feature));
                ApplyPolicies(feature, registrations);
            }

            return Snippet.From(Configuration.Options, registrations.ToArray());
        }

        private static bool HasFeatureResult(Feature feature)
        {
            return feature.Results.Length > 0
                || feature.Metadata.References.Any(reference => reference.Qualification.Moniker.ToString() == $"{feature.Name}.Result");
        }

        private static bool ShouldRegisterDefaultHandler(Feature feature)
        {
            return feature.Metadata.Handler.IsUnnamed
                && (feature.Type.IsMutational || HasFeatureResult(feature));
        }

        private static bool ShouldRegisterDefaultService(Feature feature)
        {
            return feature.Type.IsMutational && feature.Metadata.Service.IsUnnamed;
        }

        private static bool ShouldRegisterGuidAllocator(Feature feature, Unit unit)
        {
            return feature.Mutational.Type.IsCreational
                && unit.Metadata.Allocator.IsUndefined
                && unit.Identity.IsType
                && unit.Identity.Type.Equals((Qualification)typeof(Guid));
        }
    }
}