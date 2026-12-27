namespace Muify.Syntax.CSharp
{
    using MooVC.Syntax.CSharp;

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
            return @class.AttributedWith(attribute => attribute
                .Named((Name: "EmbeddedAttribute", Qualifier: "Microsoft.CodeAnalysis")));
        }
    }
}