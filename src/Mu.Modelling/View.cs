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
    using static Mu.Modelling.View_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a projection of domain facts or a reference to a named projection.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class View
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified view.
        /// </summary>
        public static readonly View Undefined = new View();

        /// <summary>
        /// Initializes a new instance of the <see cref="View"/> class.
        /// </summary>
        internal View()
        {
        }

        /// <summary>
        /// Gets the attributes exposed by the view.
        /// </summary>
        /// <value>An immutable collection of attribute definitions, empty by default.</value>
        [Descriptor("AttributedWith")]
        [Traverse(Scope = TraverseScope.None)]
        public ImmutableArray<Attribute> Attributes { get; internal set; } = ImmutableArray<Attribute>.Empty;

        /// <summary>
        /// Gets the description of the view.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets the qualified names of the facts used to render the view.
        /// </summary>
        /// <value>An immutable collection of fact names, empty by default.</value>
        [Descriptor("RenderedOn")]
        public ImmutableArray<Qualifier> Facts { get; internal set; } = ImmutableArray<Qualifier>.Empty;

        /// <summary>
        /// Gets a value indicating whether only a name is supplied to reference an existing view.
        /// </summary>
        /// <value><see langword="true"/> when the view has a name but no attributes, description or facts.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsReference => !Name.IsUnnamed
            && Attributes.IsDefaultOrEmpty
            && Description.IsUndescribed
            && Facts.IsDefaultOrEmpty;

        /// <summary>
        /// Gets a value indicating whether this view matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the name of the view.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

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
                .AndIf(!Facts.IsDefaultOrEmpty, nameof(Facts), fact => !fact.IsUnqualified, Facts)
                .And(nameof(Name), name => !name.IsUnnamed, Name)
                .Results;
        }
    }
}