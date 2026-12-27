namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Detects existing container registration methods.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Searches for a public method on a container extension class or its compiler-generated nested types.
        /// </summary>
        /// <param name="extensions">The container extension type, if present.</param>
        /// <param name="name">The registration method name.</param>
        /// <returns>Whether a public method with the given name exists.</returns>
        public static bool HasContainerExtension(this INamedTypeSymbol extensions, string name)
        {
            _ = name.MustNotBeNullOrWhiteSpace(message: HasContainerExtensionNameRequired);

            return extensions is object
                && (HasPublicContainerExtension(extensions, name) || HasNestedContainerExtension(extensions, name));
        }

        private static bool HasNestedContainerExtension(INamedTypeSymbol extensions, string name)
        {
            return extensions.GetTypeMembers()
                .Where(type => type.IsImplicitlyDeclared)
                .Any(type => type.HasContainerExtension(name));
        }

        private static bool HasPublicContainerExtension(INamedTypeSymbol extensions, string name)
        {
            return extensions.GetMembers(name)
                .OfType<IMethodSymbol>()
                .Any(method => method.DeclaredAccessibility == Accessibility.Public);
        }
    }
}