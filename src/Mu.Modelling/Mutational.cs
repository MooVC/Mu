namespace Mu.Modelling
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using Fluentify;
    using Graphify;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.Validation;
    using Valuify;
    using static Mu.Modelling.Mutational_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a feature that creates an aggregate or changes an existing one.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class Mutational
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified mutation.
        /// </summary>
        public static readonly Mutational Undefined = new Mutational();

        /// <summary>
        /// Initializes a new instance of the <see cref="Mutational"/> class.
        /// </summary>
        internal Mutational()
        {
        }

        /// <summary>
        /// Gets the name of the fact raised when the change succeeds.
        /// </summary>
        /// <value>The domain fact name, initially unnamed.</value>
        [Descriptor("Raises")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Fact { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the kind of state change, which defaults to a transition.
        /// </summary>
        /// <value>The creation or transition selected for this mutation.</value>
        [Descriptor("OfType")]
        [Hide]
        [Traverse(Scope = TraverseScope.None)]
        public Kinds Type { get; internal set; } = Kinds.Transitional;

        /// <summary>
        /// Gets a value indicating whether this mutation matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            _ = validationContext.MustNotBeNull(message: ValidateValidationContextRequired);

            if (IsUndefined)
            {
                return Array.Empty<ValidationResult>();
            }

            return validationContext
                .Include(nameof(Fact), _ => !Fact.IsUnnamed, Fact)
                .Results;
        }
    }
}