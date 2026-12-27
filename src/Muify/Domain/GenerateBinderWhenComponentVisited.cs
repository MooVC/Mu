namespace Muify.Domain
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Domain.GenerateBinderWhenComponentVisited_Resources;
    using Attribute = Mu.Modelling.Attribute;

    /// <summary>
    /// Generates a protobuf binder for an area or unit component that lacks its own binder.
    /// </summary>
    internal sealed class GenerateBinderWhenComponentVisited
        : IModelVisitor<Model.Graph.Areas.Area.Components.Component, File>,
          IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Components.Component, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Components.Component component)
        {
            _ = component.MustNotBeNull(message: ObserveComponentRequired);

            return Generate(component._Value, component.Namespace);
        }

        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Components.Component component)
        {
            _ = component.MustNotBeNull(message: ObserveComponentRequired);

            return Generate(component._Value, component.Namespace);
        }

        private static IEnumerable<File> Generate(Component component, Qualifier @namespace)
        {
            if (component.Metadata.HasBinder || component.Metadata.IsOutOfScope)
            {
                yield break;
            }

            Snippet bindings = ApplyBindings(component);

            string content = Builder
                .New<Definition>()
                .ForkOn(
                    _ => component.Metadata.Characteristics.IsRecord,
                    @true: type => type.For<Record>(record => record.WithBinder(bindings, component.Name)),
                    @false: next => next.ForkOn(
                        _ => component.Metadata.Characteristics.IsStruct,
                        @true: type => type.For<Struct>(@struct => @struct.WithBinder(bindings, component.Metadata.Characteristics, component.Name)),
                        @false: type => type.For<Class>(@class => @class.WithBinder(bindings, component.Name))))
                .From(@namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{@namespace}.{component.Name}.Binder");
        }

        private static Snippet ApplyBindings(Component component)
        {
            var bindings = new List<string>
            {
                $"var meta = model.Add(typeof({component.Name}), false);",
                string.Empty,
                "meta.UseConstructor = false;",
                string.Empty,
            };

            int index = 1;

            if (!component.Identifier.IsUndefined)
            {
                bindings.Add($"meta.Add({index++}, \"{component.Identifier.Name}\");");
            }

            foreach (Attribute property in component.Attributes)
            {
                bindings.Add($"meta.Add({index++}, \"{property.Name}\");");
            }

            bindings.Add(string.Empty);
            bindings.Add("return model;");

            return bindings.ToSnippet(Configuration.Options);
        }
    }
}