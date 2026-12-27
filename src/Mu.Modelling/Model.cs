namespace Mu.Modelling
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.ComponentModel.DataAnnotations;
    using System.Linq;
    using Fluentify;
    using Graphify;
    using Light.GuardClauses;
    using MooVC;
    using MooVC.Syntax;
    using MooVC.Syntax.Validation;
    using Valuify;
    using static Mu.Modelling.Model_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Defines the areas, naming conventions and generation options for a solution.
    /// </summary>
    [Fluentify]
#if NET5_0_OR_GREATER
    [Graphify(PropertyPrefix = "_")]
#else
    [Graphify(Mode = Modes.Synchronous, PropertyPrefix = "_")]
#endif
    [Valuify]
    public sealed partial class Model
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified model.
        /// </summary>
        public static readonly Model Undefined = new Model();

        /// <summary>
        /// Gets the areas that make up the model.
        /// </summary>
        /// <value>An immutable collection of area definitions, empty by default.</value>
        [Descriptor("Defines")]
        public ImmutableArray<Area> Areas { get; internal set; } = ImmutableArray<Area>.Empty;

        /// <summary>
        /// Gets the company name used as the first segment of generated namespaces.
        /// </summary>
        /// <value>The company name or an unnamed value when the namespace has no company prefix.</value>
        [Descriptor("For")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Company { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the description of the model.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets a value indicating whether this model matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the model name used in project names and namespaces.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the template and C# syntax settings for code generation.
        /// </summary>
        /// <value>The model configuration, initially set to the default options.</value>
        [Traverse(Scope = TraverseScope.Property)]
        public Options Options { get; internal set; } = Options.Default;

        /// <summary>
        /// Gets the optional namespace segments between the model name and each area name.
        /// </summary>
        /// <value>The optional namespace qualifier, empty by default.</value>
        [Descriptor("ScopedWithin")]
        [Traverse(Scope = TraverseScope.None)]
        public Qualifier Scope { get; internal set; } = Qualifier.Unqualified;

        /// <summary>
        /// Gets or sets the information inferred from source declarations for this model.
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

            IEnumerable<ValidationResult> results = Enumerable.Empty<ValidationResult>();

            if (Areas.IsDefaultOrEmpty)
            {
                results = new[] { new ValidationResult(ValidateAreasRequired.Format(nameof(Model), nameof(Area)), new[] { nameof(Areas) }) };
            }

            return validationContext
                .IncludeIf(!Areas.IsDefaultOrEmpty, nameof(Areas), area => !area.IsUndefined, results, Areas)
                .AndIf(!Company.IsUnnamed, nameof(Company), Company)
                .And(nameof(Name), name => !name.IsUnnamed, Name)
                .AndIf(!Scope.IsUnqualified, nameof(Scope), Scope)
                .Results;
        }
    }
}