namespace Muify.Semantics
{
    using System;
    using System.Collections.Immutable;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Service;
    using static Muify.Semantics.CompilationExtensions_Resources;

    /// <content>
    /// Discovers request metadata, service implementations and feature dependencies.
    /// </content>
    internal static partial class CompilationExtensions
    {
        /// <summary>
        /// Reads the feature request defined in the current assembly.
        /// </summary>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="names">The area, feature and unit names inferred for this project.</param>
        /// <returns>The feature definition, or the undefined feature when no matching request exists.</returns>
        public static Feature ParseFeatureModel(this Compilation compilation, (Name Area, Name Feature, Name Unit) names)
        {
            _ = compilation.MustNotBeNull(message: ParseFeatureModelCompilationRequired);
            _ = names.Area.MustNotBeNull(message: ParseFeatureModelAreaNameRequired);
            _ = names.Feature.MustNotBeNull(message: ParseFeatureModelFeatureNameRequired);
            _ = names.Unit.MustNotBeNull(message: ParseFeatureModelUnitNameRequired);

            INamedTypeSymbol request = compilation.GetTypeByMetadataName($"{compilation.AssemblyName}.{names.Feature}");

            return compilation.ParseFeatureModel(names, request);
        }

        private static Feature ParseFeatureModel(this Compilation compilation, (Name Area, Name Feature, Name Unit) names, INamedTypeSymbol request)
        {
            if (!IsCurrentAssemblyRequest(request, compilation))
            {
                return Feature.Undefined;
            }

            request.ParseFeatureMetadata(
                out INamedTypeSymbol @base,
                out INamedTypeSymbol mutation,
                out IOrderedEnumerable<IPropertySymbol> parameters,
                out IPropertySymbol[] results);

            INamedTypeSymbol service = request.ContainingNamespace.GetTypeMembers($"{request.Name}Service").FirstOrDefault();
            INamedTypeSymbol contract = request.ContainingNamespace.GetTypeMembers($"I{request.Name}Service").FirstOrDefault();
            INamedTypeSymbol grpc = service?.GetTypeMembers("Grpc").FirstOrDefault();
            INamedTypeSymbol webApi = service?.GetTypeMembers("WebApi").FirstOrDefault();
            INamedTypeSymbol options = request.GetOptions();
            INamedTypeSymbol extensions = request.ContainingNamespace.GetTypeMembers("ContainerExtensions").FirstOrDefault();
            INamedTypeSymbol applicationExtensions = request.ContainingNamespace.GetTypeMembers("WebApplicationExtensions").FirstOrDefault();
            INamedTypeSymbol builderExtensions = request.ContainingNamespace.GetTypeMembers("WebApplicationBuilderExtensions").FirstOrDefault();
            ITypeSymbol fact = mutation?.TypeArguments.FirstOrDefault();

            ITypeSymbol aggregate = @base?.TypeArguments[0]
                ?? compilation.GetTypeByMetadataName($"{request.ContainingNamespace.ContainingNamespace}.{names.Unit}");

            ITypeSymbol identity = aggregate?.GetUnitIdentityType() ?? compilation.GetTypeByMetadataName("System.Guid");

            ImmutableArray<Qualification> policies = fact is null || identity is null
                ? ImmutableArray<Qualification>.Empty
                : request.GetPolicies(fact, identity);

            Feature feature = Feature.Undefined
                .Named(names.Feature)
                .Enumerate(AddParameter, parameters)
                .Enumerate((result, subject) => result.CreateResult(subject), results)
                .WithMetadata(metadata => metadata
                    .Enumerate((reference, subject) => subject.WithReferences(reference), request.GetReferences(aggregate))
                    .Enumerate((invariant, subject) => subject.WithInvariants(invariant), request.GetInvariants(aggregate))
                    .Enumerate((policy, subject) => subject.WithPolicies(policy), policies)
                    .Enumerate((registrar, subject) => subject.WithRegistrars(registrar), request.ContainingNamespace.GetRegistrars(includeDescendants: true))
                    .Enumerate((transform, subject) => subject.WithTransforms(transform), request.GetTransforms(aggregate, fact))
                    .HasBase(request.HasUseCaseBase())
                    .HasBinder(request.HasBinder())
                    .HasBuilderBuildExtension(builderExtensions.HasApplicationExtension($"Build{request.Name}", "Microsoft.AspNetCore.Builder.WebApplicationBuilder", compilation))
                    .HasBuildExtension(applicationExtensions.HasApplicationExtension($"Build{request.Name}", "Microsoft.AspNetCore.Builder.WebApplication", compilation))
                    .HasConstructors(request.HasConstructors())
                    .HasFact(request.HasFact())
                    .HasIpcClientRegistration(extensions.HasContainerExtension("RegisterIpcClient"))
                    .HasIpcHostRegistration(extensions.HasContainerExtension("RegisterIpcHost"))
                    .HasModeRegistration(extensions.HasContainerExtension("RegisterMode"))
                    .HasGrpcClient(grpc?.GetTypeMembers("Client").Any() == true)
                    .HasGrpcService(grpc?.GetTypeMembers("Service").Any() == true)
                    .HasGrpcServiceContract(contract?.GetTypeMembers("IGrpc").Any() == true)
                    .HasRegistrar(request.HasRegistrar())
                    .HasService(service is object)
                    .HasServiceContract(contract is object)
                    .HasWebApiClient(webApi?.GetTypeMembers("Client").Any() == true)
                    .HasWebApiService(webApi?.GetTypeMembers("Service").Any() == true)
                    .IsPartial(request.IsPartial())
                    .WithHandler(request.GetImplementation("IHandler`2", "Mu.Communications.Mediation"))
                    .WithOptions(options.CatalogOptions())
                    .WithRoot(request.GetRoot(aggregate))
                    .WithService(request.GetImplementation("IService`2", "Mu.Modelling.Services"))
                    .WithTargetIdentity(@base.GetTargetIdentity()));

            if (IsNonMutationalRequest(@base, mutation))
            {
                return feature.IsNonMutational();
            }

            bool isCreational = @base.IsCreational(mutation);

            return feature.IsMutational(mutational => mutational
                .Raises(mutation.GetFactName())
                .OfType(isCreational
                    ? Mutational.Kinds.Creational
                    : Mutational.Kinds.Transitional));
        }

        private static Feature AddParameter(IPropertySymbol parameter, Feature subject)
        {
            return subject.Using(member => member
                .Named(parameter.Name)
                .OfType(parameter.Type.ToSyntax()));
        }

        private static string GetFactName(this INamedTypeSymbol mutation)
        {
            const int ExpectedArgumentsForMutationalAttribute = 1;

            return mutation is object && mutation.TypeArguments.Length == ExpectedArgumentsForMutationalAttribute
                ? mutation.TypeArguments[0].Name
                : string.Empty;
        }

        private static Symbol GetTargetIdentity(this INamedTypeSymbol @base)
        {
            return @base?.Name == TransitionalAttributeStrategy.Name
                ? @base.TypeArguments[1].ToSyntax()
                : Symbol.Undefined;
        }

        private static bool IsCreational(this INamedTypeSymbol @base, INamedTypeSymbol mutation)
        {
            return @base is object
                ? @base.Name == CreationalAttributeStrategy.Name
                : mutation.Name == $"{CreationalAttributeStrategy.Name}Attribute";
        }

        private static bool IsCurrentAssemblyRequest(INamedTypeSymbol request, Compilation compilation)
        {
            return request is object && SymbolEqualityComparer.Default.Equals(request.ContainingAssembly, compilation.Assembly);
        }

        private static bool IsFeaturePayloadProperty(IPropertySymbol property)
        {
            return property.DeclaredAccessibility == Accessibility.Public
                && !property.IsStatic
                && !property.IsIndexer
                && property.SetMethod is object;
        }

        private static bool IsNonMutationalRequest(INamedTypeSymbol @base, INamedTypeSymbol mutation)
        {
            return @base?.Name == "Query" || (@base is null && mutation is null);
        }

        private static void ParseFeatureMetadata(
            this INamedTypeSymbol request,
            out INamedTypeSymbol @base,
            out INamedTypeSymbol mutation,
            out IOrderedEnumerable<IPropertySymbol> parameters,
            out IPropertySymbol[] results)
        {
            @base = request.GetFeatureBase();

            mutation = request
                .GetAttributes()
                .Select(attribute => attribute.AttributeClass)
                .FirstOrDefault(attribute => attribute.IsMutationalAttribute());

            parameters = request
                .GetProperties(IsFeaturePayloadProperty)
                .OrderBy(property => property.Name, StringComparer.Ordinal);

            results = request.GetResults();
        }
    }
}