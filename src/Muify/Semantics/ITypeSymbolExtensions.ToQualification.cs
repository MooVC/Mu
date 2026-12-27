namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Preserves nested type names in qualified references.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Combines the containing type names and the namespace with the type name.
        /// </summary>
        /// <param name="type">The type to convert.</param>
        /// <returns>The qualification, with no namespace prefix for a global type.</returns>
        public static Qualification ToQualification(this ITypeSymbol type)
        {
            _ = type.MustNotBeNull(message: ToQualificationTypeRequired);

            string name = type.ContainingType is null
                ? type.Name
                : $"{type.ContainingType.ToQualification().Moniker}.{type.Name}";

            if (type.ContainingNamespace is null || type.ContainingNamespace.IsGlobalNamespace)
            {
                return name;
            }

            return (name, Qualifier: type.ContainingNamespace.ToDisplayString());
        }
    }
}