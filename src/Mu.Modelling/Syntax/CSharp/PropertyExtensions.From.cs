namespace Mu.Modelling.Syntax.CSharp
{
    using Ardalis.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.PropertyExtensions_Resources;
    using Attribute = Mu.Modelling.Attribute;
    using Parameter = Mu.Modelling.Parameter;

    /// <content>Builds properties from attributes and request parameters.</content>
    public static partial class PropertyExtensions
    {
        /// <summary>
        /// Configures a property from a modelled attribute.
        /// </summary>
        /// <param name="property">The property declaration to update.</param>
        /// <param name="attribute">The attribute that supplies the name, type, description and initializer.</param>
        /// <returns>The configured property declaration.</returns>
        public static Property From(this Property property, Attribute attribute)
        {
            _ = Guard.Against.Null(property, message: FromPropertyRequired);
            _ = Guard.Against.Null(attribute, message: FromAttributeRequired);

            return property
                .DescribedAs(attribute.Description)
                .Named(attribute.Name)
                .OfType(attribute.Type.AsPreferred())
                .WithDefault(GetInitializer(attribute.Default));
        }

        /// <summary>
        /// Configures a property from a request parameter.
        /// </summary>
        /// <param name="property">The property declaration to update.</param>
        /// <param name="parameter">The parameter that supplies the property type, description and initializer.</param>
        /// <returns>The configured property with a Pascal-cased name.</returns>
        public static Property From(this Property property, Parameter parameter)
        {
            _ = Guard.Against.Null(property, message: FromPropertyRequired);
            _ = Guard.Against.Null(parameter, message: FromParameterRequired);

            return property
                .DescribedAs(parameter.Description)
                .Named(parameter.Name.ToSnippet(Variable.Options.Pascal).ToString())
                .OfType(parameter.Type.AsPreferred())
                .WithDefault(GetInitializer(parameter.Default));
        }

        private static Snippet GetInitializer(Snippet value)
        {
            string initializer = value.ToString().TrimEnd();

            return initializer.Length == 0 || initializer[initializer.Length - 1] == ';'
                ? value
                : value.Append(';');
        }
    }
}