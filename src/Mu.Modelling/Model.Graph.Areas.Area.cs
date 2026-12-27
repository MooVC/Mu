namespace Mu.Modelling
{
    using System.Collections.Immutable;
    using System.Linq;
    using MooVC.Syntax;
    using Mu.Modelling.Syntax.CSharp;

    /// <content>Defines area namespaces and project dependencies in the model graph.</content>
    public partial class Model
    {
        /// <summary>
        /// Provides navigation from the root model to its elements.
        /// </summary>
        public partial class Graph
        {
            /// <summary>
            /// Groups the areas declared by the model.
            /// </summary>
            public partial class Areas
            {
                /// <summary>
                /// Resolves project references and namespace information for an area.
                /// </summary>
                public partial class Area
                {
                    /// <summary>
                    /// Gets the company, model, optional scope and area segments of the namespace.
                    /// </summary>
                    /// <value>The qualified name of the shared area project.</value>
                    public Qualifier Namespace => new Qualifier(ImmutableArray.Create(_Root.Company, _Root.Name)
                        .AddRange(_Root.Scope.ToImmutableArray())
                        .Add(_Value.Name));

                    /// <summary>
                    /// Gets the name of the area project.
                    /// </summary>
                    /// <value>The project namespace rendered as a dotted name.</value>
                    public string ProjectName => Namespace;

                    /// <summary>
                    /// Gets the model projects referenced by the types of shared component attributes.
                    /// </summary>
                    /// <value>Distinct project qualifiers inferred from the referenced type symbols.</value>
                    public ImmutableArray<Qualifier> Projects => _Value.Components
                        .SelectMany(component => component.Attributes)
                        .Select(attribute => attribute.Type)
                        .GetScopedProjects(_Root.Company, _Root.Scope, _Root.Name, _Value.Name);
                }
            }
        }
    }
}