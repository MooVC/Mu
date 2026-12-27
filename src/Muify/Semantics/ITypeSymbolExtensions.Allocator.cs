namespace Muify.Semantics
{
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Locates the allocator for a unit identity.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Searches the domain assembly and then the consuming assembly for a matching allocator.
        /// </summary>
        /// <param name="definition">The candidate unit type.</param>
        /// <param name="assembly">The assembly that consumes the unit.</param>
        /// <returns>Service metadata for the allocator, or the undefined service when none is found.</returns>
        public static Service Allocator(this ITypeSymbol definition, IAssemblySymbol assembly)
        {
            _ = definition.MustNotBeNull(message: AllocatorDefinitionRequired);
            _ = assembly.MustNotBeNull(message: AllocatorAssemblyRequired);

            ITypeSymbol identity = definition.GetUnitIdentityType();

            IEnumerable<INamedTypeSymbol> types = definition.ContainingAssembly.GlobalNamespace.GetAllTypes();

            if (!SymbolEqualityComparer.Default.Equals(definition.ContainingAssembly, assembly))
            {
                types = types.Concat(assembly.GlobalNamespace.GetAllTypes());
            }

            INamedTypeSymbol allocator = types
                .Where(type => type.TypeKind == TypeKind.Class)
                .FirstOrDefault(type => type.AllInterfaces.Any(@interface => @interface.IsAllocator(identity)));

            if (allocator is null)
            {
                return Service.Undefined;
            }

            return Service.Undefined
                .HasRegistrar(allocator.HasRegistrar())
                .IsPartial(allocator.IsPartial())
                .WithDefinition(allocator.ToQualification());
        }
    }
}