namespace Mu.Modelling.Syntax.CSharp
{
    using System.ComponentModel;
    using Ardalis.GuardClauses;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using MooVC.Syntax.Resource;
    using static Mu.Modelling.Syntax.CSharp.ParameterExtensions_Resources;
    using Attribute = Mu.Modelling.Attribute;
    using Modelling = Mu.Modelling.Parameter;
    using Result = Mu.Modelling.Result;

    /// <summary>
    /// Builds C# parameters and assignments from model definitions.
    /// </summary>
    public static partial class ParameterExtensions
    {
        /// <summary>
        /// Builds a C# parameter from a domain attribute.
        /// </summary>
        /// <param name="parameter">The parameter declaration to update.</param>
        /// <param name="attribute">The domain attribute that supplies the name, type and description.</param>
        /// <returns>The configured parameter, including any default value.</returns>
        public static Parameter From(this Parameter parameter, Attribute attribute)
        {
            return parameter.From(attribute.Default, attribute.Description, attribute.Name, attribute.Type);
        }

        /// <summary>
        /// Builds a C# parameter from a request parameter.
        /// </summary>
        /// <param name="parameter">The parameter declaration to update.</param>
        /// <param name="source">The request parameter that supplies the name, type and description.</param>
        /// <returns>The configured parameter, including any default value.</returns>
        public static Parameter From(this Parameter parameter, Modelling source)
        {
            return parameter.From(source.Default, source.Description, source.Name, source.Type);
        }

        /// <summary>
        /// Builds a C# parameter from a feature result.
        /// </summary>
        /// <param name="parameter">The parameter declaration to update.</param>
        /// <param name="result">The feature result that supplies the name, type and description.</param>
        /// <returns>The configured parameter without a default value.</returns>
        public static Parameter From(this Parameter parameter, Result result)
        {
            return parameter.From(Snippet.Empty, result.Description, result.Name, result.Type);
        }

        private static Parameter From(this Parameter parameter, Snippet @default, Description description, Variable name, Symbol type)
        {
            _ = Guard.Against.Null(parameter, message: FromParameterRequired);
            _ = Guard.Against.Null(@default, message: FromDefaultRequired);
            _ = Guard.Against.Null(description, message: FromDescriptionRequired);
            _ = Guard.Against.Null(name, message: FromNameRequired);
            _ = Guard.Against.Null(type, message: FromTypeRequired);

            return parameter
                .DefaultedTo(@default)
                .ForkOn(
                    _ => description.IsUndescribed,
                    @true: _ => _,
                    @false: subject => subject.AttributedWith(
                        typeof(DescriptionAttribute),
                        attribute => attribute.WithArguments((Name: string.Empty, Value: $"\"{description}\""))))
                .Named(name)
                .OfType(type.AsPreferred());
        }
    }
}