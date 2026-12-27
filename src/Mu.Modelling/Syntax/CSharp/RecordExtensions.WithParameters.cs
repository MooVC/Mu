namespace Mu.Modelling.Syntax.CSharp
{
    using System.Collections.Generic;
    using System.Linq;
    using Ardalis.GuardClauses;
    using MooVC;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.RecordExtensions_Resources;
    using Attribute = Mu.Modelling.Attribute;
    using Parameter = Mu.Modelling.Parameter;
    using Result = Mu.Modelling.Result;

    /// <content>Builds positional record parameters from model definitions.</content>
    public static partial class RecordExtensions
    {
        /// <summary>
        /// Adds positional parameters for the domain attributes in name order.
        /// </summary>
        /// <param name="record">The record declaration to update.</param>
        /// <param name="attributes">The domain attributes to represent.</param>
        /// <returns>The record with the additional parameters.</returns>
        public static Record WithParameters(this Record record, IEnumerable<Attribute> attributes)
        {
            _ = Guard.Against.Null(record, message: WithParametersRecordRequired);
            _ = Guard.Against.Null(attributes, message: WithParametersAttributesRequired);

            return record.Enumerate(
                (current, subject) => subject.WithParameters(parameter => parameter.From(current)),
                attributes.OrderBy(attribute => attribute.Name));
        }

        /// <summary>
        /// Adds positional parameters for the request parameters in name order.
        /// </summary>
        /// <param name="record">The record declaration to update.</param>
        /// <param name="parameters">The request parameters to represent.</param>
        /// <returns>The record with the additional parameters.</returns>
        public static Record WithParameters(this Record record, IEnumerable<Parameter> parameters)
        {
            _ = Guard.Against.Null(record, message: WithParametersRecordRequired);
            _ = Guard.Against.Null(parameters, message: WithParametersParametersRequired);

            return record.Enumerate(
                (current, subject) => subject.WithParameters(parameter => parameter.From(current)),
                parameters.OrderBy(parameter => parameter.Name));
        }

        /// <summary>
        /// Adds positional parameters for the feature results in name order.
        /// </summary>
        /// <param name="record">The record declaration to update.</param>
        /// <param name="results">The feature results to represent.</param>
        /// <returns>The record with the additional parameters.</returns>
        public static Record WithParameters(this Record record, IEnumerable<Result> results)
        {
            _ = Guard.Against.Null(record, message: WithParametersRecordRequired);
            _ = Guard.Against.Null(results, message: WithParametersResultsRequired);

            return record.Enumerate(
                (current, subject) => subject.WithParameters(parameter => parameter.From(current)),
                results.OrderBy(result => result.Name));
        }
    }
}