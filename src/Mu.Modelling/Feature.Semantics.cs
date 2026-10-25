namespace Mu.Modelling
{
    using System.Collections.Immutable;
    using Fluentify;
    using MooVC.Syntax.CSharp;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    public partial class Feature
    {
        [Fluentify]
        [Valuify]
        internal sealed partial class Semantics
        {
            public static readonly Semantics OutOfScope = new Semantics();

            public Qualification Handler { get; set; } = Qualification.Unnamed;

            public bool HasBase { get; set; } = true;

            public bool HasBinder { get; set; } = true;

            public bool HasBuilderBuildExtension { get; set; }

            public bool HasBuildExtension { get; set; }

            public bool HasConstructors { get; set; } = true;

            public bool HasFact { get; set; } = true;

            public bool HasIpcClientRegistration { get; set; }

            public bool HasIpcHostRegistration { get; set; }

            public bool HasModeRegistration { get; set; }

            public bool HasRegistrar { get; set; } = true;

            public bool HasGrpcClient { get; set; } = true;

            public bool HasGrpcService { get; set; } = true;

            public bool HasGrpcServiceContract { get; set; } = true;

            public bool HasService { get; set; } = true;

            public bool HasServiceContract { get; set; } = true;

            public bool HasWebApiClient { get; set; } = true;

            public bool HasWebApiService { get; set; } = true;

            public ImmutableArray<Qualification> Invariants { get; set; } = ImmutableArray<Qualification>.Empty;

            [Ignore]
            public bool IsOutOfScope => this == OutOfScope;

            public bool IsPartial { get; set; }

            public Poco Options { get; set; } = Poco.Undefined;

            public ImmutableArray<Poco> References { get; set; } = ImmutableArray<Poco>.Empty;

            public ImmutableArray<Qualification> Registrars { get; set; } = ImmutableArray<Qualification>.Empty;

            public Qualification Root { get; set; } = Qualification.Unnamed;

            public Qualification Service { get; set; } = Qualification.Unnamed;

            public Symbol TargetIdentity { get; set; } = Symbol.Undefined;

            public ImmutableArray<Qualification> Transforms { get; set; } = ImmutableArray<Qualification>.Empty;
        }
    }
}