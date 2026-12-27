namespace Mu.Modelling
{
    using System.Diagnostics.CodeAnalysis;
    using MooVC.Syntax;

    /// <content>Defines unit component namespaces and project names in the model graph.</content>
    public partial class Model
    {
        /// <content>Exposes unit component namespaces and project names during traversal.</content>
        public partial class Graph
        {
            /// <content>Provides access to unit component namespaces and project names through the model's areas.</content>
            public partial class Areas
            {
                /// <content>Resolves unit component namespaces and project names relative to the area.</content>
                public partial class Area
                {
                    /// <content>Provides access to unit component namespaces and project names through the area's units.</content>
                    public partial class Units
                    {
                        /// <content>Resolves unit component namespaces and project names relative to the unit.</content>
                        public partial class Unit
                        {
                            /// <summary>
                            /// Groups the components declared by the unit.
                            /// </summary>
                            [SuppressMessage("Critical Code Smell", "S3218:Inner class members should not shadow outer class \"static\" or type members", Justification = "Class is auto-generated.")]
                            public partial class Components
                            {
                                /// <summary>
                                /// Locates a component in the unit project.
                                /// </summary>
                                public partial class Component
                                {
                                    /// <summary>
                                    /// Gets the namespace inherited from the containing unit.
                                    /// </summary>
                                    /// <value>The qualified namespace of the declaring project.</value>
                                    public Qualifier Namespace => Components.Unit.Namespace;

                                    /// <summary>
                                    /// Gets the name of the unit project.
                                    /// </summary>
                                    /// <value>The project namespace rendered as a dotted name.</value>
                                    public string ProjectName => Components.Unit.ProjectName;
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}