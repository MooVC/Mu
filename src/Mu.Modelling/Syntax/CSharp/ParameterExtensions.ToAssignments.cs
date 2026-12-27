namespace Mu.Modelling.Syntax.CSharp
{
    using System.Collections.Immutable;
    using System.Linq;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using static Mu.Modelling.Syntax.CSharp.ParameterExtensions_Resources;
    using Parameter = Mu.Modelling.Parameter;

    /// <content>Generates assignments for a request constructor.</content>
    public static partial class ParameterExtensions
    {
        /// <summary>
        /// Assigns camel-cased parameters to their Pascal-cased properties in name order.
        /// </summary>
        /// <param name="parameters">The model parameters to assign.</param>
        /// <param name="options">The formatting options for the snippet.</param>
        /// <returns>The assignment statements, or an empty snippet when there are no parameters.</returns>
        public static Snippet ToAssignments(this ImmutableArray<Parameter> parameters, Snippet.Options options)
        {
            _ = options.MustNotBeNull(message: ToAssignmentsOptionsRequired);

            if (parameters.IsDefaultOrEmpty)
            {
                return Snippet.Empty;
            }

            _ = parameters.MustNotContainNull(message: ToAssignmentsParameterRequired);

            string[] assignments = parameters
                .OrderBy(parameter => parameter.Name)
                .Select(parameter =>
                {
                    var property = parameter.Name.ToSnippet(Variable.Options.Pascal);
                    var variable = parameter.Name.ToSnippet(Variable.Options.Camel);

                    return $"{property} = {variable};";
                })
                .ToArray();

            return Snippet.From(options, assignments);
        }
    }
}