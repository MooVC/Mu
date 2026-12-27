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
    using static Mu.Modelling.Area_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Groups related units and the components and lists they share.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class Area
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified area.
        /// </summary>
        public static readonly Area Undefined = new Area();

        /// <summary>
        /// Initializes a new instance of the <see cref="Area"/> class.
        /// </summary>
        internal Area()
        {
        }

        /// <summary>
        /// Gets the description of the area.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets the domain components shared by units in this area.
        /// </summary>
        /// <value>An immutable collection of component definitions, empty by default.</value>
        [Descriptor("Owns")]
        public ImmutableArray<Component> Components { get; internal set; } = ImmutableArray<Component>.Empty;

        /// <summary>
        /// Gets a value indicating whether this area matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the named lists available throughout the area.
        /// </summary>
        /// <value>An immutable collection of list definitions, empty by default.</value>
        [Descriptor("Sets")]
        public ImmutableArray<List> Lists { get; internal set; } = ImmutableArray<List>.Empty;

        /// <summary>
        /// Gets the name of the area.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the units for which the area is responsible.
        /// </summary>
        /// <value>An immutable collection of aggregate units, empty by default.</value>
        [Descriptor("ResponsibleFor")]
        public ImmutableArray<Unit> Units { get; internal set; } = ImmutableArray<Unit>.Empty;

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            _ = validationContext.MustNotBeNull(message: ValidateValidationContextRequired);

            if (IsUndefined)
            {
                return Array.Empty<ValidationResult>();
            }

            return validationContext
                .IncludeIf(!Components.IsDefaultOrEmpty, nameof(Components), component => !component.IsUndefined, Components)
                .AndIf(!Lists.IsDefaultOrEmpty, nameof(Lists), list => !list.IsUndefined, Lists)
                .And(nameof(Name), name => !name.IsUnnamed, Name)
                .AndIf(!Units.IsDefaultOrEmpty, nameof(Units), unit => !unit.IsUndefined, Units)
                .Results;
        }
    }
}