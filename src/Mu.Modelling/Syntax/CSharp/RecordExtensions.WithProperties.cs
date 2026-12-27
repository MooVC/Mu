namespace Mu.Modelling.Syntax.CSharp
{
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.RecordExtensions_Resources;
    using Parameter = Mu.Modelling.Parameter;

    /// <content>Builds record properties from model parameters.</content>
    public static partial class RecordExtensions
    {
        /// <summary>
        /// Adds init-only properties in name order.
        /// </summary>
        /// <param name="record">The record declaration to update.</param>
        /// <param name="parameters">The parameters that define the properties.</param>
        /// <returns>The record with the additional properties.</returns>
        public static Record WithProperties(this Record record, IEnumerable<Parameter> parameters)
        {
            _ = record.MustNotBeNull(message: WithPropertiesRecordRequired);
            _ = parameters.MustNotBeNull(message: WithPropertiesParametersRequired);

            return record.Enumerate(
                (current, subject) => subject
                    .WithProperties(property => property
                        .From(current)
                        .WithBehaviours(behaviours => behaviours
                            .WithSet(setter => setter
                                .WithMode(Property.Methods.Setter.Modes.Init)))),
                parameters.OrderBy(parameter => parameter.MustNotBeNull(message: WithPropertiesParameterRequired).Name));
        }
    }
}