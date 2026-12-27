namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Reads the identity argument of a unit attribute.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Resolves the qualified name of the identity type.
        /// </summary>
        /// <param name="definition">The candidate unit type.</param>
        /// <returns>The identity qualification, or an unnamed qualification when no identity is declared.</returns>
        public static Qualification GetUnitIdentity(this ITypeSymbol definition)
        {
            _ = definition.MustNotBeNull(message: GetUnitIdentityDefinitionRequired);

            ITypeSymbol identityType = definition.GetUnitIdentityType();

            if (identityType is null)
            {
                return Qualification.Unnamed;
            }

            return identityType.ToQualification();
        }

        /// <summary>
        /// Finds the identity type supplied to the unit attribute.
        /// </summary>
        /// <param name="definition">The candidate unit type.</param>
        /// <returns>The type argument, or null when the unit attribute provides none.</returns>
        public static ITypeSymbol GetUnitIdentityType(this ITypeSymbol definition)
        {
            _ = definition.MustNotBeNull(message: GetUnitIdentityTypeDefinitionRequired);

            AttributeData match = definition
                .GetAttributes()
                .FirstOrDefault(attribute => attribute.AttributeClass != null
                    && attribute.AttributeClass.IsUnitAttribute());

            INamedTypeSymbol unitType = match?.AttributeClass;

            if (unitType is null || unitType.TypeArguments.Length == 0)
            {
                return default;
            }

            return unitType.TypeArguments[0];
        }
    }
}