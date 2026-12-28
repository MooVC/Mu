namespace Mu.Modelling
{
    using System.Collections.Immutable;
    using Fluentify;
    using MooVC.Syntax.CSharp;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <content>Describes the implementation discovered for a feature.</content>
    public partial class Feature
    {
        /// <summary>
        /// Identifies the existing request, service and transport members used to generate a feature.
        /// </summary>
        [Fluentify]
        [Valuify]
        internal sealed partial class Semantics
        {
            /// <summary>
            /// Represents a case where the feature is outside the current generation scope.
            /// </summary>
            public static readonly Semantics OutOfScope = new Semantics();

            /// <summary>
            /// Gets or sets the qualified name of the handler for the request.
            /// </summary>
            /// <value>The qualified type name or an unnamed value when no matching type was found.</value>
            public Qualification Handler { get; set; } = Qualification.Unnamed;

            /// <summary>
            /// Gets or sets a value indicating whether the request inherits a use case base type.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasBase { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the request already supplies a serialization binder.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasBinder { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the application builder already has a build extension for this feature.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            public bool HasBuilderBuildExtension { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the web application already has a build extension for this feature.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            public bool HasBuildExtension { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the request declares an explicit constructor.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasConstructors { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the mutation attribute refers to an existing fact class.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasFact { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the feature supplies a client registration method for interprocess communication.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            public bool HasIpcClientRegistration { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the feature supplies a host registration method for interprocess communication.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            public bool HasIpcHostRegistration { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the feature supplies its own execution mode registration.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            public bool HasModeRegistration { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the request supplies its own registrar.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasRegistrar { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the feature has a gRPC client.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasGrpcClient { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the feature has a gRPC service implementation.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasGrpcService { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the service contract includes a gRPC contract.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasGrpcServiceContract { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether a service class exists under the feature's conventional name.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasService { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether an interface exists under the feature's conventional service contract name.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasServiceContract { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the feature has a web API client.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasWebApiClient { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the feature has a web API service implementation.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasWebApiService { get; set; } = true;

            /// <summary>
            /// Gets or sets the invariants discovered for the request and its aggregate.
            /// </summary>
            /// <value>An immutable collection of invariant types, empty by default.</value>
            public ImmutableArray<Qualification> Invariants { get; set; } = ImmutableArray<Qualification>.Empty;

            /// <summary>
            /// Gets a value indicating whether this metadata matches <see cref="OutOfScope"/>.
            /// </summary>
            /// <value><see langword="true"/> when the generator can skip this metadata.</value>
            [Ignore]
            public bool IsOutOfScope => this == OutOfScope;

            /// <summary>
            /// Gets or sets a value indicating whether the feature request is declared as a partial type.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            public bool IsPartial { get; set; }

            /// <summary>
            /// Gets or sets the configuration type associated with this feature.
            /// </summary>
            /// <value>The options declaration, or an undefined type when no options were found.</value>
            public Poco Options { get; set; } = Poco.Undefined;

            /// <summary>
            /// Gets or sets the policies subscribed to the fact raised by this feature.
            /// </summary>
            /// <value>Concrete policy types in registration order, empty by default.</value>
            public ImmutableArray<Qualification> Policies { get; set; } = ImmutableArray<Qualification>.Empty;

            /// <summary>
            /// Gets or sets the data types referenced by the request and its results.
            /// </summary>
            /// <value>An immutable collection of referenced data types, empty by default.</value>
            public ImmutableArray<Poco> References { get; set; } = ImmutableArray<Poco>.Empty;

            /// <summary>
            /// Gets or sets the registrars discovered in the feature namespace and its descendants.
            /// </summary>
            /// <value>An immutable collection of registrar types, empty by default.</value>
            public ImmutableArray<Qualification> Registrars { get; set; } = ImmutableArray<Qualification>.Empty;

            /// <summary>
            /// Gets or sets the qualified name of the root service for the request and its aggregate.
            /// </summary>
            /// <value>The qualified type name or an unnamed value when no matching type was found.</value>
            public Qualification Root { get; set; } = Qualification.Unnamed;

            /// <summary>
            /// Gets or sets the qualified name of the service implementation for this request.
            /// </summary>
            /// <value>The qualified type name or an unnamed value when no matching type was found.</value>
            public Qualification Service { get; set; } = Qualification.Unnamed;

            /// <summary>
            /// Gets or sets the target identity type for a transition, when specified.
            /// </summary>
            /// <value>The identity symbol or an undefined symbol when the request does not target an existing instance.</value>
            public Symbol TargetIdentity { get; set; } = Symbol.Undefined;

            /// <summary>
            /// Gets or sets the transforms that apply the feature's fact to the aggregate.
            /// </summary>
            /// <value>An immutable collection of transform types, empty by default.</value>
            public ImmutableArray<Qualification> Transforms { get; set; } = ImmutableArray<Qualification>.Empty;
        }
    }
}