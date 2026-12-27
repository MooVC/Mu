namespace Mu.Modelling
{
    using System.Collections.Immutable;
    using System.Linq;
    using MooVC.Syntax;
    using Mu.Modelling.Syntax.CSharp;

    /// <content>Defines aggregate project names and dependencies in the model graph.</content>
    public partial class Model
    {
        /// <content>Exposes aggregate project names and dependencies during traversal.</content>
        public partial class Graph
        {
            /// <content>Provides access to aggregate project names and dependencies through the model's areas.</content>
            public partial class Areas
            {
                /// <content>Resolves aggregate project names and dependencies relative to the area.</content>
                public partial class Area
                {
                    /// <summary>
                    /// Groups the aggregate units belonging to an area.
                    /// </summary>
                    public partial class Units
                    {
                        /// <summary>
                        /// Resolves the domain project and dependencies of an aggregate unit.
                        /// </summary>
                        public sealed partial class Unit
                        {
                            /// <summary>
                            /// Gets a value indicating whether the area declares shared components.
                            /// </summary>
                            /// <value><see langword="true"/> when the parent area contains one or more components.</value>
                            public bool HasKernel => Units.Area._Value.Components.Length > 0;

                            /// <summary>
                            /// Gets the name of the area's shared domain project.
                            /// </summary>
                            /// <value>The namespace of the parent area rendered as a dotted name.</value>
                            public string KernelName => Units.Area.Namespace;

                            /// <summary>
                            /// Gets the area namespace extended with the unit name.
                            /// </summary>
                            /// <value>The area namespace followed by the unit name.</value>
                            public Qualifier Namespace => Units.Area.Namespace.Append(_Value.Name);

                            /// <summary>
                            /// Gets the name of the unit project.
                            /// </summary>
                            /// <value>The project namespace rendered as a dotted name.</value>
                            public string ProjectName => Namespace;

                            /// <summary>
                            /// Gets the other unit projects referenced by aggregate state, components, features or views.
                            /// </summary>
                            /// <value>Distinct project qualifiers inferred from the referenced type symbols.</value>
                            public ImmutableArray<Qualifier> Projects => _Value.Attributes
                                .Select(attribute => attribute.Type)
                                .Union(_Value.Components
                                    .SelectMany(component => component.Attributes)
                                    .Select(attribute => attribute.Type))
                                .Union(_Value.Features
                                    .SelectMany(feature => feature.Parameters)
                                    .Select(parameter => parameter.Type))
                                .Union(_Value.Features
                                    .SelectMany(feature => feature.Results)
                                    .Select(result => result.Type))
                                 .Union(_Value.Views
                                    .SelectMany(view => view.Attributes)
                                    .Select(view => view.Type))
                                .GetScopedProjects(_Root.Company, _Root.Scope, _Root.Name, Units.Area._Value.Name, _Value.Name);
                        }
                    }
                }
            }
        }
    }
}