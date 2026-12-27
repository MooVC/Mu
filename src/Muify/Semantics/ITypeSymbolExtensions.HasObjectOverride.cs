namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Detects overrides of methods inherited from object.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Matches the name, return type and ordered parameter types of an override.
        /// </summary>
        /// <param name="symbol">The type to inspect.</param>
        /// <param name="name">The method name.</param>
        /// <param name="returnType">The expected special return type.</param>
        /// <param name="parameters">The parameter types in declaration order.</param>
        /// <returns>Whether the type declares an instance override with that signature.</returns>
        public static bool HasObjectOverride(this ITypeSymbol symbol, string name, SpecialType returnType, params SpecialType[] parameters)
        {
            _ = symbol.MustNotBeNull(message: HasObjectOverrideSymbolRequired);
            _ = name.MustNotBeNullOrWhiteSpace(message: HasObjectOverrideNameRequired);
            _ = parameters.MustNotBeNull(message: HasObjectOverrideParametersRequired);

            return symbol.GetMembers(name)
                .OfType<IMethodSymbol>()
                .Any(method => method.IsOverride
                    && !method.IsStatic
                    && method.ReturnType.SpecialType == returnType
                    && method.Parameters.Select(parameter => parameter.Type.SpecialType).SequenceEqual(parameters));
        }
    }
}