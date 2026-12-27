namespace Mu.Modelling
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using Fluentify;
    using Graphify;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using MooVC.Syntax.Validation;
    using Valuify;
    using static Mu.Modelling.Result_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a named, typed value returned by a feature.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class Result
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified result.
        /// </summary>
        public static readonly Result Undefined = new Result();

        /// <summary>
        /// Initializes a new instance of the <see cref="Result"/> class.
        /// </summary>
        internal Result()
        {
        }

        /// <summary>
        /// Gets the description of the result.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets a value indicating whether this result matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the name of the result.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the C# type of the result.
        /// </summary>
        /// <value>The declared type symbol or an undefined symbol before configuration.</value>
        [Descriptor("OfType")]
        [Traverse(Scope = TraverseScope.None)]
        public Symbol Type { get; internal set; } = Symbol.Undefined;

        /// <summary>
        /// Creates a result from a name and a type.
        /// </summary>
        /// <param name="source">The name and type of the result.</param>
        /// <returns>The result with the supplied name and type.</returns>
        public static implicit operator Result((Name Name, Symbol Type) source)
        {
            _ = source.Name.MustNotBeNull(message: ImplicitNameRequired);
            _ = source.Type.MustNotBeNull(message: ImplicitTypeRequired);

            return new Result()
                .Named(source.Name)
                .OfType(source.Type);
        }

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            _ = validationContext.MustNotBeNull(message: ValidateValidationContextRequired);

            if (IsUndefined)
            {
                return Array.Empty<ValidationResult>();
            }

            return validationContext
                .Include(nameof(Name), _ => !Name.IsUnnamed, Name)
                .And(nameof(Type), _ => !Type.IsUndefined, Type)
                .Results;
        }
    }
}