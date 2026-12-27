namespace Muify.Semantics
{
    using System;
    using System.Linq;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using MooVC.Syntax.CSharp;
    using static Muify.Semantics.INamedTypeSymbolExtensions_Resources;

    /// <content>
    /// Locates concrete services for a request.
    /// </content>
    internal static partial class INamedTypeSymbolExtensions
    {
        /// <summary>
        /// Finds a class that implements the specified service contract for a request.
        /// </summary>
        /// <param name="request">The feature request whose namespace is searched.</param>
        /// <param name="metadataName">The interface metadata name, including generic arity.</param>
        /// <param name="qualifier">The namespace that declares the interface.</param>
        /// <returns>The first match in ordinal name order, or an unnamed qualification.</returns>
        public static Qualification GetImplementation(this INamedTypeSymbol request, string metadataName, string qualifier)
        {
            _ = request.MustNotBeNull(message: GetImplementationRequestRequired);
            _ = metadataName.MustNotBeNullOrWhiteSpace(message: GetImplementationMetadataNameRequired);
            _ = qualifier.MustNotBeNullOrWhiteSpace(message: GetImplementationQualifierRequired);

            INamedTypeSymbol implementation = request.ContainingNamespace.GetAllTypes()
                .Where(IsConcreteServiceType)
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal)
                .FirstOrDefault(type => type.AllInterfaces.Any(@interface =>
                    IsRequestedServiceInterface(@interface, request, metadataName, qualifier)));

            return implementation is null ? Qualification.Unnamed : implementation.ToQualification();
        }

        private static bool IsConcreteServiceType(INamedTypeSymbol type)
        {
            return type.TypeKind == TypeKind.Class && !type.IsAbstract && !type.IsGenericType;
        }

        private static bool IsRequestedServiceInterface(INamedTypeSymbol @interface, INamedTypeSymbol request, string metadataName, string qualifier)
        {
            return @interface.OriginalDefinition.MetadataName == metadataName
                && @interface.ContainingNamespace.ToDisplayString() == qualifier
                && @interface.TypeArguments.Length == 2
                && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], request);
        }
    }
}