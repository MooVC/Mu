namespace Muify.Syntax.CSharp
{
    using Light.GuardClauses;
    using MooVC.Syntax.CSharp;
    using static Muify.Syntax.CSharp.ClassExtensions_Resources;

    /// <summary>
    /// Builds class declarations for generated attributes, binders and registrars.
    /// </summary>
    internal static partial class ClassExtensions
    {
        /// <summary>
        /// Marks a generated attribute class as embedded in the consuming assembly.
        /// </summary>
        /// <param name="class">The class declaration to annotate.</param>
        /// <returns>The declaration with the Roslyn embedded attribute.</returns>
        public static Class AddEmbeddedAttribute(this Class @class)
        {
            _ = @class.MustNotBeNull(message: AddEmbeddedAttributeClassRequired);

            return @class.AttributedWith(attribute => attribute
                .Named((Name: "EmbeddedAttribute", Qualifier: "Microsoft.CodeAnalysis")));
        }
    }
}