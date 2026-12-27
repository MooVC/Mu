namespace Muify.Syntax.CSharp
{
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;

    /// <content>
    /// Declares dependencies on generated service classes.
    /// </content>
    internal static partial class ClassExtensions
    {
        /// <summary>
        /// Validates a primary constructor argument when initializing its backing field.
        /// </summary>
        /// <param name="class">The class to extend.</param>
        /// <param name="name">The name of the constructor argument.</param>
        /// <param name="type">The type of the dependency.</param>
        /// <param name="message">The localized message for the failed dependency check.</param>
        /// <param name="assertion">The Light.GuardClauses check to apply.</param>
        /// <returns>The class with the parameter and a private read-only field.</returns>
        internal static Class WithDependency(this Class @class, string name, Symbol type, string message, string assertion = nameof(Check.MustNotBeNull))
        {
            return @class
                .WithParameters((Name: name, Type: type))
                .WithFields(field => field
                    .Named($"_{name}")
                    .OfType(type)
                    .WithDefault(GuardClause.Expression(assertion, name, message)));
        }
    }
}