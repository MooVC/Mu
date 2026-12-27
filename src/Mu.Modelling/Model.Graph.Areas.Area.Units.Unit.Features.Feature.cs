namespace Mu.Modelling
{
    using MooVC.Syntax;

    /// <content>Defines feature project names and domain references in the model graph.</content>
    public partial class Model
    {
        /// <content>Exposes feature project names and domain references during traversal.</content>
        public partial class Graph
        {
            /// <content>Provides access to feature project names and domain references through the model's areas.</content>
            public partial class Areas
            {
                /// <content>Resolves feature project names and domain references relative to the area.</content>
                public partial class Area
                {
                    /// <content>Provides access to feature project names and domain references through the area's units.</content>
                    public partial class Units
                    {
                        /// <content>Resolves feature project names and domain references relative to the unit.</content>
                        public partial class Unit
                        {
                            /// <summary>
                            /// Groups the features of an aggregate unit.
                            /// </summary>
                            public partial class Features
                            {
                                /// <summary>
                                /// Identifies the project that implements a feature and its associated domain project.
                                /// </summary>
                                public partial class Feature
                                {
                                    /// <summary>
                                    /// Gets the domain project name of the unit that owns the feature.
                                    /// </summary>
                                    /// <value>The project name of the containing unit.</value>
                                    public string DomainName => Features.Unit.ProjectName;

                                    /// <summary>
                                    /// Gets the unit namespace extended with the feature name.
                                    /// </summary>
                                    /// <value>The unit namespace followed by the feature name.</value>
                                    public Qualifier Namespace => Features.Unit.Namespace.Append(_Value.Name);

                                    /// <summary>
                                    /// Gets the name of the feature project.
                                    /// </summary>
                                    /// <value>The project namespace rendered as a dotted name.</value>
                                    public string ProjectName => Namespace;
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}