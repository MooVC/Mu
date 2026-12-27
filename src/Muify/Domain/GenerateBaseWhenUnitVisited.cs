namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using static Muify.Domain.GenerateBaseWhenUnitVisited_Resources;

    /// <summary>
    /// Adds the aggregate base class to partial unit records that have no declared base.
    /// </summary>
    internal sealed class GenerateBaseWhenUnitVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit unit)
        {
            _ = unit.MustNotBeNull(message: ObserveUnitRequired);

            if (!unit._Value.Metadata.IsPartial || unit._Value.Metadata.HasBase || unit._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            var content = Builder
                .New<Definition>()
                .For<Record>(record => record
                    .DerivesFrom((Name: "Aggregate", Qualifier: "Mu.Modelling.State"))
                    .Named(unit._Value.Name))
                .From(unit.Namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{unit.Namespace}.{unit._Value.Name}");
        }
    }
}