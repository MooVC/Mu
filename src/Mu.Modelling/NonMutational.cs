namespace Mu.Modelling
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using Fluentify;
    using Graphify;
    using Light.GuardClauses;
    using MooVC.Syntax.Validation;
    using Valuify;
    using static Mu.Modelling.NonMutational_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a query that returns a view without changing aggregate state.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class NonMutational
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified query.
        /// </summary>
        public static readonly NonMutational Undefined = new NonMutational();

        /// <summary>
        /// Initializes a new instance of the <see cref="NonMutational"/> class.
        /// </summary>
        internal NonMutational()
        {
        }

        /// <summary>
        /// Gets the store that supplies the data for the query.
        /// </summary>
        /// <value>The selected store. The read store is used by default.</value>
        [Descriptor("From")]
        [Hide]
        [Traverse(Scope = TraverseScope.None)]
        public Kinds Source { get; internal set; } = Kinds.ReadStore;

        /// <summary>
        /// Gets the view returned by the query.
        /// </summary>
        /// <value>The projection definition or a reference to a view by name.</value>
        [Descriptor("Using")]
        [Traverse(Scope = TraverseScope.None)]
        public View View { get; internal set; } = View.Undefined;

        /// <summary>
        /// Gets a value indicating whether this query matches <see cref="Undefined"/>.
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
                .Include(nameof(View), _ => !View.IsUndefined, View)
                .Results;
        }
    }
}