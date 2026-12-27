namespace Mu.Modelling
{
    using System.Diagnostics.CodeAnalysis;
    using MooVC.Syntax;

    /// <content>Defines unit list namespaces and project names in the model graph.</content>
    public partial class Model
    {
        /// <content>Exposes unit list namespaces and project names during traversal.</content>
        public partial class Graph
        {
            /// <content>Provides access to unit list namespaces and project names through the model's areas.</content>
            public partial class Areas
            {
                /// <content>Resolves unit list namespaces and project names relative to the area.</content>
                public partial class Area
                {
                    /// <content>Provides access to unit list namespaces and project names through the area's units.</content>
                    public partial class Units
                    {
                        /// <content>Resolves unit list namespaces and project names relative to the unit.</content>
                        public partial class Unit
                        {
                            /// <summary>
                            /// Groups the lists declared by the unit.
                            /// </summary>
                            [SuppressMessage("Critical Code Smell", "S3218:Inner class members should not shadow outer class \"static\" or type members", Justification = "The class is auto-generated.")]
                            public partial class Lists
                            {
                                /// <summary>
                                /// Locates a named list in the unit project.
                                /// </summary>
                                public sealed partial class List
                                {
                                    /// <summary>
                                    /// Gets the namespace inherited from the containing unit.
                                    /// </summary>
                                    /// <value>The qualified namespace of the declaring project.</value>
                                    public Qualifier Namespace => Lists.Unit.Namespace;

                                    /// <summary>
                                    /// Gets the name of the unit project.
                                    /// </summary>
                                    /// <value>The project namespace rendered as a dotted name.</value>
                                    public string ProjectName => Lists.Unit.ProjectName;
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}