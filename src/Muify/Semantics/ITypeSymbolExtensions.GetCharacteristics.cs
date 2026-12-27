namespace Muify.Semantics
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <summary>
    /// Inspects Roslyn type symbols to build the model and determine which members Muify can generate.
    /// </summary>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Captures the kind and modifiers of a declaration.
        /// </summary>
        /// <param name="symbol">The type to inspect.</param>
        /// <returns>Flags describing the type as a class, interface, record, struct, readonly type or ref-like type.</returns>
        public static Characteristics GetCharacteristics(this ITypeSymbol symbol)
        {
            _ = symbol.MustNotBeNull(message: GetCharacteristicsSymbolRequired);

            return Characteristics.Undefined
                .IsClass(symbol.TypeKind == TypeKind.Class)
                .IsInterface(symbol.TypeKind == TypeKind.Interface)
                .IsRecord(symbol.IsRecord)
                .IsReadOnly(symbol.IsReadOnly)
                .IsRef(symbol.IsRefLikeType)
                .IsStruct(symbol.TypeKind == TypeKind.Struct);
        }
    }
}