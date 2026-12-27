namespace Muify.Semantics
{
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;
    using ModellingResult = Mu.Modelling.Result;

    /// <content>
    /// Recognizes nested feature results.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Looks for a nested record named <c>Result</c>.
        /// </summary>
        /// <param name="request">The feature request to inspect.</param>
        /// <returns>The result record, or null when the request declares none.</returns>
        public static INamedTypeSymbol GetResultType(this ITypeSymbol request)
        {
            _ = request.MustNotBeNull(message: GetResultTypeRequestRequired);

            return request
                .GetTypeMembers()
                .FirstOrDefault(type => type.IsRecord && type.Name == typeof(ModellingResult).Name);
        }
    }
}