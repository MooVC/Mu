namespace Mu.Modelling
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.ComponentModel.DataAnnotations;
    using Fluentify;
    using Graphify;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.Validation;
    using Valuify;
    using static Mu.Modelling.Feature_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Defines an operation on a unit, including its inputs, results and effect on state.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class Feature
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified feature.
        /// </summary>
        public static readonly Feature Undefined = new Feature();

        /// <summary>
        /// Initializes a new instance of the <see cref="Feature"/> class.
        /// </summary>
        internal Feature()
        {
        }

        /// <summary>
        /// Gets the description of the feature.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets a value indicating whether this feature matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the fact and state change associated with a mutational feature.
        /// </summary>
        /// <value>The change definition, or an undefined mutation for a query.</value>
        [Hide]
        [Traverse(Scope = TraverseScope.None)]
        public Mutational Mutational { get; internal set; } = Mutational.Undefined;

        /// <summary>
        /// Gets the name of the feature.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the data source and view for a non-mutational feature.
        /// </summary>
        /// <value>The query definition, or an undefined query for a mutation.</value>
        [Hide]
        [Traverse(Scope = TraverseScope.None)]
        public NonMutational NonMutational { get; internal set; } = NonMutational.Undefined;

        /// <summary>
        /// Gets the inputs accepted by the feature.
        /// </summary>
        /// <value>An immutable collection of request parameters, empty by default.</value>
        [Descriptor("Using")]
        [Traverse(Scope = TraverseScope.None)]
        public ImmutableArray<Parameter> Parameters { get; internal set; } = ImmutableArray<Parameter>.Empty;

        /// <summary>
        /// Gets the values returned by the feature.
        /// </summary>
        /// <value>An immutable collection of result fields, empty by default.</value>
        [Descriptor("Returning")]
        [Traverse(Scope = TraverseScope.None)]
        public ImmutableArray<Result> Results { get; internal set; } = ImmutableArray<Result>.Empty;

        /// <summary>
        /// Gets the kind of operation performed by the feature.
        /// </summary>
        /// <value>The selected feature kind. The default is mutational.</value>
        [Descriptor("OfType")]
        [Traverse(Scope = TraverseScope.None)]
        public Kinds Type { get; internal set; } = Kinds.Mutational;

        /// <summary>
        /// Gets or sets the information inferred from source declarations for this feature.
        /// </summary>
        /// <value>The source metadata or the out-of-scope marker for a manually defined model.</value>
        internal Semantics Metadata { get; set; } = Semantics.OutOfScope;

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            _ = validationContext.MustNotBeNull(message: ValidateValidationContextRequired);

            if (IsUndefined)
            {
                return Array.Empty<ValidationResult>();
            }

            return validationContext
                .IncludeIf(Type.IsMutational, nameof(Mutational), mutational => !mutational.IsUndefined, Mutational)
                .And(nameof(Name), _ => !Name.IsUnnamed, Name)
                .AndIf(Type.IsNonMutational, nameof(NonMutational), nonmutational => !nonmutational.IsUndefined, NonMutational)
                .AndIf(!Parameters.IsDefaultOrEmpty, nameof(Parameters), parameter => !parameter.IsUndefined, Parameters)
                .Results;
        }
    }
}