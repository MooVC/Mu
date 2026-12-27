namespace Muify.Semantics
{
    using System;
    using Microsoft.CodeAnalysis;

    /// <content>
    /// Identifies serializable output properties.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Finds the bindable properties on a request’s nested result record.
        /// </summary>
        /// <param name="request">The feature request to inspect.</param>
        /// <returns>The result properties, or an empty array when there is no result record.</returns>
        public static IPropertySymbol[] GetResults(this ITypeSymbol request)
        {
            INamedTypeSymbol result = request.GetResultType();

            if (result is null)
            {
                return Array.Empty<IPropertySymbol>();
            }

            return result.GetProperties(IsBindableReferenceProperty);
        }
    }
}