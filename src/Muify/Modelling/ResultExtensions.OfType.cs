namespace Muify.Modelling
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using Muify.Semantics;
    using static Muify.Modelling.ResultExtensions_Resources;

    /// <summary>
    /// Maps Roslyn types to feature result members.
    /// </summary>
    internal static partial class ResultExtensions
    {
        /// <summary>
        /// Sets the declared type of a result member.
        /// </summary>
        /// <param name="result">The result member to update.</param>
        /// <param name="type">The Roslyn type of the corresponding property.</param>
        /// <returns>The result member with its type expressed as C# syntax.</returns>
        public static Result OfType(this Result result, ITypeSymbol type)
        {
            _ = result.MustNotBeNull(message: OfTypeResultRequired);
            _ = type.MustNotBeNull(message: OfTypeTypeRequired);

            return result.OfType(type.ToSyntax());
        }
    }
}