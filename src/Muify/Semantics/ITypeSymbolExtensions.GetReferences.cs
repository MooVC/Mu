namespace Muify.Semantics
{
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC;
    using Mu.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Collects types that may need protobuf bindings.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Describes the properties and enclosing declarations of a referenced type.
        /// </summary>
        /// <param name="type">The referenced type.</param>
        /// <param name="assembly">The assembly in which generated declarations can extend partial types.</param>
        /// <returns>The declaration, accessibility and binding information for the type.</returns>
        public static Poco CatalogReference(this ITypeSymbol type, IAssemblySymbol assembly)
        {
            _ = type.MustNotBeNull(message: CatalogReferenceTypeRequired);
            _ = assembly.MustNotBeNull(message: CatalogReferenceAssemblyRequired);

            return CatalogReference(type, assembly, new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default));
        }

        /// <summary>
        /// Collects serialization metadata for types used by the request and its result.
        /// </summary>
        /// <param name="symbol">The feature request to inspect.</param>
        /// <param name="aggregate">The aggregate whose bindings can be reused, if known.</param>
        /// <returns>The distinct referenced types excluding the request itself.</returns>
        public static ImmutableArray<Poco> GetReferences(this ITypeSymbol symbol, ITypeSymbol aggregate = null)
        {
            _ = symbol.MustNotBeNull(message: GetReferencesSymbolRequired);

            var domainBindings = new HashSet<ITypeSymbol>(GetDomainBindings(aggregate, symbol), SymbolEqualityComparer.Default);

            return symbol
                .GetReferencedTypes()
                .Concat(symbol.GetResultTypes())
                .Where(type => !SymbolEqualityComparer.Default.Equals(type, symbol))
                .Distinct<ITypeSymbol>(SymbolEqualityComparer.Default)
                .Select(type => CatalogReference(type, symbol.ContainingAssembly, domainBindings))
                .ToImmutableArray();
        }

        private static Poco CatalogReference(ITypeSymbol type, IAssemblySymbol assembly, ISet<ITypeSymbol> domainBindings)
        {
            INamedTypeSymbol[] containers = GetReferenceContainers(type).ToArray();

            return Poco.Undefined
                .Enumerate((property, poco) => poco.WithAttributes(attribute => attribute.From(property)), type.GetProperties(IsBindableReferenceProperty))
                .Enumerate(
                    (container, poco) => poco.WithContainingTypes(Poco.Undefined
                        .WithCharacteristics(container.GetCharacteristics())
                        .WithQualification(container.ToQualification())),
                    containers)
                .HasBinder(type is INamedTypeSymbol named && named.HasBinder())
                .HasDomainBinder(domainBindings.Contains(type))
                .IsAccessible(IsAccessibleReference(type) && containers.All(IsAccessibleReference))
                .IsPartial(CanExtendReference(type, assembly) && containers.All(container => CanExtendReference(container, assembly)))
                .WithCharacteristics(type.GetCharacteristics())
                .WithQualification(type.ToQualification());
        }

        private static bool CanExtendReference(ITypeSymbol type, IAssemblySymbol assembly)
        {
            return type.IsPartial()
                && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, assembly);
        }

        private static bool CanUseDomainBinder(ITypeSymbol type, ITypeSymbol request)
        {
            return type is INamedTypeSymbol named
                && (named.TypeKind == TypeKind.Class || named.TypeKind == TypeKind.Struct)
                && (named.HasBinder() || CanExtendReference(type, request.ContainingAssembly));
        }

        private static IEnumerable<ITypeSymbol> GetDomainBindings(ITypeSymbol aggregate, ITypeSymbol request)
        {
            if (aggregate is null)
            {
                yield break;
            }

            if (CanUseDomainBinder(aggregate, request))
            {
                yield return aggregate;
            }

            foreach (ITypeSymbol component in aggregate.GetReferencedTypes().Where(type => CanUseDomainBinder(type, request)))
            {
                yield return component;
            }
        }

        private static IEnumerable<INamedTypeSymbol> GetReferenceContainers(ITypeSymbol type)
        {
            for (INamedTypeSymbol container = type.ContainingType; container is object; container = container.ContainingType)
            {
                yield return container;
            }
        }

        private static bool IsAccessibleReference(ITypeSymbol type)
        {
            return type is INamedTypeSymbol named
                && named.Arity == 0
                && !named.IsFileLocal
                && (named.DeclaredAccessibility == Accessibility.Public || named.DeclaredAccessibility == Accessibility.Internal);
        }

        private static bool IsBindableReferenceProperty(IPropertySymbol property)
        {
            return property.DeclaredAccessibility == Accessibility.Public
                && !property.IsStatic
                && !property.IsIndexer
                && property.SetMethod is object;
        }
    }
}