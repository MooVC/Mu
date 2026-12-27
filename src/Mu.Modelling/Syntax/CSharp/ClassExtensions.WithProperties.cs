namespace Mu.Modelling.Syntax.CSharp
{
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.ClassExtensions_Resources;
    using Attribute = Mu.Modelling.Attribute;

    /// <content>Builds class properties from model attributes.</content>
    public static partial class ClassExtensions
    {
        /// <summary>
        /// Adds properties in name order.
        /// </summary>
        /// <param name="class">The class declaration to update.</param>
        /// <param name="attributes">The attributes that define the properties.</param>
        /// <returns>The class with the additional properties.</returns>
        public static Class WithProperties(this Class @class, IEnumerable<Attribute> attributes)
        {
            _ = @class.MustNotBeNull(message: WithPropertiesClassRequired);
            _ = attributes.MustNotBeNull(message: WithPropertiesAttributesRequired);

            return @class.Enumerate(
                (attribute, subject) => subject.WithProperties(property => property.From(attribute)),
                attributes.OrderBy(attribute => attribute.MustNotBeNull(message: WithPropertiesAttributeRequired).Name));
        }
    }
}