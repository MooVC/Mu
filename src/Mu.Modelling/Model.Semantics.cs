namespace Mu.Modelling
{
    using System.Collections.Immutable;
    using Fluentify;
    using Graphify;
    using MooVC.Syntax.CSharp;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <content>Describes the project's role in the compiled application.</content>
    public partial class Model
    {
        /// <summary>
        /// Records the assemblies, entry points and serialization bindings used to generate application startup code.
        /// </summary>
        [Fluentify]
        [Valuify]
        internal sealed partial class Semantics
        {
            /// <summary>
            /// Represents a case where application metadata is unavailable.
            /// </summary>
            public static readonly Semantics OutOfScope = new Semantics();

            /// <summary>
            /// Gets or sets the namespace for generated application extensions.
            /// </summary>
            /// <value>The namespace for the generated host or feature, empty by default.</value>
            [Traverse(Scope = TraverseScope.None)]
            public string ApplicationNamespace { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the assembly names available to the model.
            /// </summary>
            /// <value>An immutable collection of assembly names, empty by default.</value>
            [Traverse(Scope = TraverseScope.None)]
            public ImmutableArray<string> Assemblies { get; set; } = ImmutableArray<string>.Empty;

            /// <summary>
            /// Gets or sets the serialization binders discovered for the application.
            /// </summary>
            /// <value>An immutable collection of binder types, empty by default.</value>
            [Traverse(Scope = TraverseScope.None)]
            public ImmutableArray<Qualification> Binders { get; set; } = ImmutableArray<Qualification>.Empty;

            /// <summary>
            /// Gets or sets the name used for the application's build extension.
            /// </summary>
            /// <value>The application-specific build method name, empty by default.</value>
            [Traverse(Scope = TraverseScope.None)]
            public string BuildName { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the feature requests available to the host.
            /// </summary>
            /// <value>An immutable collection of qualified request names, empty by default.</value>
            [Traverse(Scope = TraverseScope.None)]
            public ImmutableArray<Qualification> Features { get; set; } = ImmutableArray<Qualification>.Empty;

            /// <summary>
            /// Gets or sets a value indicating whether the web application already provides its build extension.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            [Traverse(Scope = TraverseScope.None)]
            public bool HasApplicationBuildExtension { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether an assembly binder already exists.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            [Traverse(Scope = TraverseScope.None)]
            public bool HasBinder { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the application builder already provides its build extension.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            [Traverse(Scope = TraverseScope.None)]
            public bool HasBuilderBuildExtension { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether an entry point or program source already exists.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            [Traverse(Scope = TraverseScope.None)]
            public bool HasProgram { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the project produces an executable.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            [Traverse(Scope = TraverseScope.None)]
            public bool IsExecutable { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the project hosts features from other assemblies.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            [Traverse(Scope = TraverseScope.None)]
            public bool IsHost { get; set; }

            /// <summary>
            /// Gets a value indicating whether this metadata matches <see cref="OutOfScope"/>.
            /// </summary>
            /// <value><see langword="true"/> when the generator can skip this metadata.</value>
            [Ignore]
            public bool IsOutOfScope => this == OutOfScope;

            /// <summary>
            /// Gets or sets a value indicating whether the project supplies shared model types.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            [Traverse(Scope = TraverseScope.None)]
            public bool IsSharedProject { get; set; }

            /// <summary>
            /// Gets or sets the types eligible for binding in a shared model assembly.
            /// </summary>
            /// <value>An immutable collection of shared type definitions, empty by default.</value>
            [Traverse(Scope = TraverseScope.None)]
            public ImmutableArray<Poco> SharedTypes { get; set; } = ImmutableArray<Poco>.Empty;
        }
    }
}