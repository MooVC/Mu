namespace Mu.Modelling
{
    using MooVC.Syntax;

    /// <content>Defines area component namespaces and project names in the model graph.</content>
    public partial class Model
    {
        /// <content>Exposes area component namespaces and project names during traversal.</content>
        public partial class Graph
        {
            /// <content>Provides access to area component namespaces and project names through the model's areas.</content>
            public partial class Areas
            {
                /// <content>Resolves area component namespaces and project names relative to the area.</content>
                public partial class Area
                {
                    /// <summary>
                    /// Groups the components declared by the area.
                    /// </summary>
                    public partial class Components
                    {
                        /// <summary>
                        /// Locates a component in the area project.
                        /// </summary>
                        public partial class Component
                        {
                            /// <summary>
                            /// Gets the namespace inherited from the containing area.
                            /// </summary>
                            /// <value>The qualified namespace of the declaring project.</value>
                            public Qualifier Namespace => Components.Area.Namespace;

                            /// <summary>
                            /// Gets the name of the area project.
                            /// </summary>
                            /// <value>The project namespace rendered as a dotted name.</value>
                            public string ProjectName => Components.Area.ProjectName;
                        }
                    }
                }
            }
        }
    }
}