namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Determines whether a declared fact can be reused.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Inspects the fact type argument on the request’s mutation attribute.
        /// </summary>
        /// <param name="request">The feature request to inspect.</param>
        /// <returns>Whether the fact type resolves to a class.</returns>
        public static bool HasFact(this ITypeSymbol request)
        {
            _ = request.MustNotBeNull(message: HasFactRequestRequired);

            ITypeSymbol fact = request
                .GetAttributes()
                .Select(attribute => attribute.AttributeClass)
                .Where(attribute => attribute.IsMutationalAttribute())
                .Select(attribute => attribute.TypeArguments[0])
                .FirstOrDefault();

            return fact?.TypeKind == TypeKind.Class;
        }
    }
}