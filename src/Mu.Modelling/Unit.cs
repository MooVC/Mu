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
    using MooVC.Syntax.CSharp;
    using MooVC.Syntax.Validation;
    using Valuify;
    using static Mu.Modelling.Unit_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Defines an aggregate and the features that create, change or query it.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class Unit
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified unit.
        /// </summary>
        public static readonly Unit Undefined = new Unit();

        /// <summary>
        /// Initializes a new instance of the <see cref="Unit"/> class.
        /// </summary>
        internal Unit()
        {
        }

        /// <summary>
        /// Gets the attributes that make up the aggregate state.
        /// </summary>
        /// <value>An immutable collection of attribute definitions, empty by default.</value>
        [Descriptor("AttributedWith")]
        [Traverse(Scope = TraverseScope.None)]
        public ImmutableArray<Attribute> Attributes { get; internal set; } = ImmutableArray<Attribute>.Empty;

        /// <summary>
        /// Gets the components owned by this unit.
        /// </summary>
        /// <value>An immutable collection of component definitions, empty by default.</value>
        [Descriptor("Owns")]
        public ImmutableArray<Component> Components { get; internal set; } = ImmutableArray<Component>.Empty;

        /// <summary>
        /// Gets the description of the unit.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets the operations available for this aggregate.
        /// </summary>
        /// <value>An immutable collection of feature definitions, empty by default.</value>
        [Descriptor("Featuring")]
        public ImmutableArray<Feature> Features { get; internal set; } = ImmutableArray<Feature>.Empty;

        /// <summary>
        /// Gets the identity definition used to distinguish aggregate instances.
        /// </summary>
        /// <value>The configured definition, initially a GUID identity.</value>
        [Descriptor("IdentifiedBy")]
        public Identity Identity { get; internal set; } = Identity.Default;

        /// <summary>
        /// Gets a value indicating whether this unit matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the lists defined within this unit.
        /// </summary>
        /// <value>An immutable collection of list definitions, empty by default.</value>
        [Descriptor("Sets")]
        public ImmutableArray<List> Lists { get; internal set; } = ImmutableArray<List>.Empty;

        /// <summary>
        /// Gets the name of the unit.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the views defined over this aggregate.
        /// </summary>
        /// <value>An immutable collection of view definitions, empty by default.</value>
        [Descriptor("SeenAs")]
        public ImmutableArray<View> Views { get; internal set; } = ImmutableArray<View>.Empty;

        /// <summary>
        /// Gets or sets the information inferred from source declarations for this unit.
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
                .IncludeIf(!Attributes.IsDefaultOrEmpty, nameof(Attributes), attribute => !attribute.IsUndefined, Attributes)
                .AndIf(!Components.IsDefaultOrEmpty, nameof(Components), component => !component.IsUndefined, Components)
                .AndIf(!Features.IsDefaultOrEmpty, nameof(Features), feature => !feature.IsUndefined, Features)
                .AndIf(!Lists.IsDefaultOrEmpty, nameof(Lists), list => !list.IsUndefined, Lists)
                .And(nameof(Name), name => !name.IsUnnamed, Name)
                .AndIf(!Views.IsDefaultOrEmpty, nameof(Views), view => !view.IsUndefined, Views)
                .Results;
        }
    }
}