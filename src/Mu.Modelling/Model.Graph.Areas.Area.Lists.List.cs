namespace Mu.Modelling
{
    using System.Diagnostics.CodeAnalysis;
    using MooVC.Syntax;

    /// <content>Defines area list namespaces and project names in the model graph.</content>
    public partial class Model
    {
        /// <content>Exposes area list namespaces and project names during traversal.</content>
        public partial class Graph
        {
            /// <content>Provides access to area list namespaces and project names through the model's areas.</content>
            public partial class Areas
            {
                /// <content>Resolves area list namespaces and project names relative to the area.</content>
                public partial class Area
                {
                    /// <summary>
                    /// Groups the lists declared by the area.
                    /// </summary>
                    [SuppressMessage("Critical Code Smell", "S3218:Inner class members should not shadow outer class \"static\" or type members", Justification = "The class is auto-generated.")]
                    public partial class Lists
                    {
                        /// <summary>
                        /// Locates a named list in the area project.
                        /// </summary>
                        public sealed partial class List
                        {
                            /// <summary>
                            /// Gets the namespace inherited from the containing area.
                            /// </summary>
                            /// <value>The qualified namespace of the declaring project.</value>
                            public Qualifier Namespace => Lists.Area.Namespace;

                            /// <summary>
                            /// Gets the name of the area project.
                            /// </summary>
                            /// <value>The project namespace rendered as a dotted name.</value>
                            public string ProjectName => Lists.Area.ProjectName;
                        }
                    }
                }
            }
        }
    }
}