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
    using static Mu.Modelling.List_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Defines a named set of domain values.
    /// </summary>
    [Valuify]
    [Fluentify]
    public sealed partial class List
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified list.
        /// </summary>
        public static readonly List Undefined = new List();

        /// <summary>
        /// Initializes a new instance of the <see cref="List"/> class.
        /// </summary>
        internal List()
        {
        }

        /// <summary>
        /// Gets the description of the list.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets a value indicating whether this list matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the name of the list.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the members available in this list.
        /// </summary>
        /// <value>An immutable collection of named values, empty by default.</value>
        [Descriptor("Containing")]
        [Traverse(Scope = TraverseScope.None)]
        public ImmutableArray<Member> Members { get; internal set; } = ImmutableArray<Member>.Empty;

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            _ = validationContext.MustNotBeNull(message: ValidateValidationContextRequired);

            if (IsUndefined)
            {
                return Array.Empty<ValidationResult>();
            }

            return validationContext
                .Include(nameof(Name), name => !name.IsUnnamed, Name)
                .AndIf(!Members.IsDefaultOrEmpty, nameof(Members), member => !member.IsUndefined, Members)
                .Results;
        }
    }
}