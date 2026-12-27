namespace Muify.Semantics
{
    using Microsoft.CodeAnalysis;

    /// <content>
    /// Recognizes use case inheritance.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        private const string BehaviorNamespace = "Mu.Modelling.Behavior";
        private const string UseCaseName = "UseCase";

        /// <summary>
        /// Examines the inheritance chain of a feature request.
        /// </summary>
        /// <param name="request">The feature request to inspect.</param>
        /// <returns>Whether the request derives from <c>Mu.Modelling.Behavior.UseCase</c>.</returns>
        public static bool HasUseCaseBase(this ITypeSymbol request)
        {
            ITypeSymbol current = request.BaseType;

            while (current is object)
            {
                if (current.Name == UseCaseName
                    && current.ContainingNamespace.ToDisplayString() == BehaviorNamespace)
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }
    }
}