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
    using static Mu.Modelling.Component_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a domain value or an entity with an identifying attribute.
    /// </summary>
    [Valuify]
    [Fluentify]
    public sealed partial class Component
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified component.
        /// </summary>
        public static readonly Component Undefined = new Component();

        /// <summary>
        /// Initializes a new instance of the <see cref="Component"/> class.
        /// </summary>
        internal Component()
        {
        }

        /// <summary>
        /// Gets the properties that describe the component.
        /// </summary>
        /// <value>An immutable collection of attribute definitions, empty by default.</value>
        [Descriptor("AttributedWith")]
        [Traverse(Scope = TraverseScope.None)]
        public ImmutableArray<Attribute> Attributes { get; internal set; } = ImmutableArray<Attribute>.Empty;

        /// <summary>
        /// Gets the description of the component.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets a value indicating whether this component matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the attribute that identifies an entity, or an undefined attribute for a value.
        /// </summary>
        /// <value>The identifying attribute for an entity or an undefined attribute for a value.</value>
        [Descriptor("IdentifiedBy")]
        [Traverse(Scope = TraverseScope.None)]
        public Attribute Identifier { get; internal set; } = Attribute.Undefined;

        /// <summary>
        /// Gets the name of the component.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the views defined over this component.
        /// </summary>
        /// <value>An immutable collection of view definitions, empty by default.</value>
        [Descriptor("SeenAs")]
        public ImmutableArray<View> Views { get; internal set; } = ImmutableArray<View>.Empty;

        /// <summary>
        /// Gets or sets the information inferred from source declarations for this component.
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
                .AndIf(!Identifier.IsUndefined, nameof(Identifier), Identifier)
                .And(nameof(Name), name => !name.IsUnnamed, Name)
                .AndIf(!Views.IsDefaultOrEmpty, nameof(Views), view => !view.IsUndefined, Views)
                .Results;
        }
    }
}