namespace Mu.Modelling.Syntax.CSharp
{
    using System.Collections.Immutable;
    using MooVC.Syntax.CSharp;

    /// <summary>
    /// Converts model types to C# symbols and identifies project references.
    /// </summary>
    public static partial class SymbolExtensions
    {
        /// <summary>
        /// Selects the preferred representation of a C# type.
        /// </summary>
        /// <param name="symbol">The type used by the model.</param>
        /// <returns>An immutable array type for an array symbol, or the original symbol otherwise.</returns>
        internal static Symbol AsPreferred(this Symbol symbol)
        {
            if (!symbol.IsArray)
            {
                return symbol;
            }

            Symbol wrapper = typeof(ImmutableArray<>);

            return wrapper.WithArguments(argument => argument
                .IsNullable(symbol.IsNullable)
                .Named(symbol.Name));
        }
    }
}