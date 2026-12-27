namespace Muify
{
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis.CSharp;
    using MooVC.Syntax;

    /// <summary>
    /// Renders argument checks in generated code without introducing namespace imports.
    /// </summary>
    internal static class GuardClause
    {
        /// <summary>
        /// Builds a null check with a localized message.
        /// </summary>
        /// <param name="parameter">The identifier to check.</param>
        /// <param name="message">The message to emit when the argument is null.</param>
        /// <returns>The guard statement for the generated method.</returns>
        internal static Snippet NotNull(string parameter, string message)
        {
            return Snippet.From(Configuration.Options, $"_ = {Expression(nameof(Check.MustNotBeNull), parameter, message)};");
        }

        /// <summary>
        /// Renders a guard expression that can also initialize a constructor dependency.
        /// </summary>
        /// <param name="assertion">The Light.GuardClauses check to apply.</param>
        /// <param name="parameter">The identifier to check.</param>
        /// <param name="message">The localized message for the failed check.</param>
        /// <returns>The guard invocation with a quoted C# message literal.</returns>
        internal static string Expression(string assertion, string parameter, string message)
        {
            return $"global::Light.GuardClauses.Check.{assertion}({parameter}, message: {SymbolDisplay.FormatLiteral(message, quote: true)})";
        }
    }
}