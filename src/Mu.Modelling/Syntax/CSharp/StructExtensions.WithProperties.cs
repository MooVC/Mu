namespace Mu.Modelling.Syntax.CSharp
{
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.StructExtensions_Resources;
    using Attribute = Mu.Modelling.Attribute;

    /// <content>Builds struct properties from model attributes.</content>
    public static partial class StructExtensions
    {
        /// <summary>
        /// Adds init-only properties in name order.
        /// </summary>
        /// <param name="struct">The struct declaration to update.</param>
        /// <param name="attributes">The attributes that define the properties.</param>
        /// <returns>The struct with the additional properties.</returns>
        public static Struct WithProperties(this Struct @struct, IEnumerable<Attribute> attributes)
        {
            _ = attributes.MustNotBeNull(message: WithPropertiesAttributesRequired);
            _ = @struct.MustNotBeNull(message: WithPropertiesStructRequired);

            return @struct.Enumerate(
                (current, subject) => subject
                    .WithProperties(property => property
                        .From(current)
                        .WithBehaviours(behaviours => behaviours
                            .WithSet(setter => setter
                                .WithMode(Property.Methods.Setter.Modes.Init)))),
                attributes.OrderBy(parameter => parameter.MustNotBeNull(message: WithPropertiesAttributeRequired).Name));
        }
    }
}