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
    using static Mu.Modelling.Member_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a named value within a domain list.
    /// </summary>
    [Valuify]
    [Fluentify]
    public sealed partial class Member
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified member.
        /// </summary>
        public static readonly Member Undefined = new Member();

        /// <summary>
        /// Initializes a new instance of the <see cref="Member"/> class.
        /// </summary>
        internal Member()
        {
        }

        /// <summary>
        /// Gets the description of the member.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets a value indicating whether this member matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the name of the member.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Creates a list member from a name.
        /// </summary>
        /// <param name="name">The member name.</param>
        /// <returns>A member with the supplied name and no description.</returns>
        public static implicit operator Member(Name name)
        {
            _ = name.MustNotBeNull(message: ImplicitNameRequired);

            return new Member()
                .Named(name);
        }

        /// <summary>
        /// Creates a list member with descriptive text.
        /// </summary>
        /// <param name="member">The description and name of the member.</param>
        /// <returns>A member with the supplied description and name.</returns>
        public static implicit operator Member((Description Description, Name Name) member)
        {
            _ = member.Description.MustNotBeNull(message: ImplicitDescriptionRequired);
            _ = member.Name.MustNotBeNull(message: ImplicitNameRequired);

            return new Member()
                .DescribedAs(member.Description)
                .Named(member.Name);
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
                .Include(nameof(Name), name => !name.IsUnnamed, Name)
                .Results;
        }
    }
}