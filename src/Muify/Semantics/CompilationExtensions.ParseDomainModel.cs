namespace Muify.Semantics
{
    using System;
    using System.Linq;
    using System.Threading;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC;
    using MooVC.Syntax;
    using Mu.Modelling;
    using static Muify.Semantics.CompilationExtensions_Resources;
    using static Muify.Semantics.INamedTypeSymbolExtensions;

    /// <content>
    /// Discovers the aggregate, its members and related domain services.
    /// </content>
    internal static partial class CompilationExtensions
    {
        /// <summary>
        /// Builds a domain model from a unit definition and an optional feature.
        /// </summary>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="feature">The feature to include, or the undefined feature for a unit project.</param>
        /// <param name="names">The area and unit names used to locate the domain model.</param>
        /// <param name="cancellationToken">The token used to cancel model discovery.</param>
        /// <param name="domainNamespace">The domain namespace, or null to infer it from the assembly name.</param>
        /// <returns>The domain model, or the undefined model when the unit cannot be identified.</returns>
        public static Model ParseDomainModel(this Compilation compilation, Feature feature, (Name Area, Name Unit) names, CancellationToken cancellationToken, string domainNamespace = null)
        {
            _ = compilation.MustNotBeNull(message: ParseDomainModelCompilationRequired);
            _ = feature.MustNotBeNull(message: ParseDomainModelFeatureRequired);
            _ = names.Area.MustNotBeNull(message: ParseDomainModelAreaNameRequired);
            _ = names.Unit.MustNotBeNull(message: ParseDomainModelUnitNameRequired);

            cancellationToken.ThrowIfCancellationRequested();

            if (domainNamespace is null)
            {
                string projectNamespace = compilation.AssemblyName ?? string.Empty;
                int separator = projectNamespace.LastIndexOf('.');
                domainNamespace = feature.IsUndefined || separator < 0 ? projectNamespace : projectNamespace.Substring(0, separator);
            }

            INamedTypeSymbol definition = compilation.GetTypeByMetadataName($"{domainNamespace}.{names.Unit}");

            if (definition.GetProjectKind() != ProjectKind.Unit)
            {
                return Model.Undefined;
            }

            definition.IdentifyMembers(out Component[] components, out List[] lists, cancellationToken);

            IOrderedEnumerable<IPropertySymbol> attributes = definition
                .GetProperties(IsAggregateStateProperty)
                .OrderBy(property => property.Name, StringComparer.Ordinal);

            return Model.Undefined
                .Defines(area => area
                    .Named(names.Area)
                    .ResponsibleFor(unit => unit
                        .Enumerate(
                            (property, subject) => subject.AttributedWith(attribute => attribute
                                .Named(property.Name)
                                .OfType(property.Type.ToSyntax())),
                            attributes)
                        .IdentifiedBy(definition.GetUnitIdentity())
                        .Named(names.Unit)
                        .WithMetadata(metadata => metadata
                            .Enumerate((registrar, subject) => subject.WithRegistrars(registrar), definition.ContainingNamespace.GetRegistrars())
                            .IsPartial(definition.IsPartial())
                            .HasBase(definition.HasAggregateBase())
                            .HasBinder(definition.HasBinder())
                            .HasRegistrar(definition.HasRegistrar())
                            .WithAllocator(definition.Allocator(compilation.Assembly)))
                        .Enumerate((defined, subject) => subject.Featuring(defined), feature.IsUndefined ? Array.Empty<Feature>() : new[] { feature })
                        .Owns(components)
                        .Sets(lists)));
        }

        private static bool IsAggregateStateProperty(IPropertySymbol property)
        {
            return property.DeclaredAccessibility == Accessibility.Public
                && !property.IsStatic
                && !property.IsIndexer
                && property.SetMethod?.DeclaredAccessibility == Accessibility.Public;
        }
    }
}