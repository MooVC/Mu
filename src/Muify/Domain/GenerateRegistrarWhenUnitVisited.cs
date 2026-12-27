namespace Muify.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Configuration;
    using static Muify.Domain.GenerateRegistrarWhenUnitVisited_Resources;

    /// <summary>
    /// Generates a registrar for the unit’s protobuf bindings, write store and custom registrars.
    /// </summary>
    internal sealed class GenerateRegistrarWhenUnitVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit unit)
        {
            _ = unit.MustNotBeNull(message: ObserveUnitRequired);

            if (!unit._Value.Metadata.IsPartial || unit._Value.Metadata.HasRegistrar || unit._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            Snippet registrations = ApplyRegistrars(unit);

            string content = Builder
                .New<Definition>()
                .For<Record>(record => record.WithRegistrar(registrations, unit._Value.Name))
                .From(unit.Namespace)
                .Referencing((Alias: string.Empty, Qualifier: "SimpleInjector"))
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{unit.Namespace}.{unit._Value.Name}.Registrar");
        }

        private static Snippet ApplyRegistrars(Model.Graph.Areas.Area.Units.Unit unit)
        {
            var registrations = unit._Value.Components
                .Where(component => !component.Metadata.IsOutOfScope)
                .OrderBy(component => component.Name.ToString(), StringComparer.Ordinal)
                .Select(component => (Symbol)(component.Name, Qualifier: unit.Namespace))
                .Distinct()
                .Select(component => component.ToBinding(whenUndefined: true))
                .ToList();

            Symbol self = (unit._Value.Name, Qualifier: unit.Namespace);

            registrations.Add(self.ToBinding(whenUndefined: true));
            registrations.Add(string.Empty);

            Symbol extensions = (Name: "ContainerExtensions", Qualifier: "Mu.Persistence.Composition");

            Symbol identity = unit._Value.Identity.IsType && unit._Value.Identity.Type.IsUnnamed
                ? Identity.Default.GetSymbol(unit.Namespace)
                : unit._Value.Identity.GetSymbol(unit.Namespace);

            registrations.Add($"_ = {Render(extensions)}.RegisterWriteStore<{Render(self)}, {Render(identity)}>(container, configuration);");

            registrations.AddRange(unit._Value.Metadata.Registrars
                .Select(registrar => $"_ = global::Mu.Composition.ContainerExtensions.RegisterOnce<{Render((Symbol)registrar)}>(container, configuration);"));

            return Snippet.From(Configuration.Options, registrations.ToArray());
        }
    }
}