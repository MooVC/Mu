namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Domain.GenerateBinderWhenUnitVisited_Resources;
    using Attribute = Mu.Modelling.Attribute;

    /// <summary>
    /// Generates the protobuf mapping for aggregate propositions, revision and unit attributes.
    /// </summary>
    internal sealed class GenerateBinderWhenUnitVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit unit)
        {
            _ = unit.MustNotBeNull(message: ObserveUnitRequired);

            if (!unit._Value.Metadata.IsPartial || unit._Value.Metadata.HasBinder || unit._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            Snippet bindings = ApplyBindings(unit);

            string content = Builder
                .New<Definition>()
                .For<Record>(record => record.WithBinder(bindings, unit._Value.Name))
                .From(unit.Namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{unit.Namespace}.{unit._Value.Name}.Binder");
        }

        private static Snippet ApplyBindings(Model.Graph.Areas.Area.Units.Unit unit)
        {
            var bindings = new List<string>
            {
                $"var meta = model.Add(typeof({unit._Value.Name}), false);",
                string.Empty,
                "meta.UseConstructor = false;",
                string.Empty,
                "meta.Add(1, \"Propositions\");",
                "meta.Add(2, \"Revision\");",
            };

            int index = 3;

            foreach (Attribute property in unit._Value.Attributes)
            {
                bindings.Add($"meta.Add({index++}, \"{property.Name}\");");
            }

            bindings.Add(string.Empty);
            bindings.Add("return model;");

            return bindings.ToSnippet(Configuration.Options);
        }
    }
}