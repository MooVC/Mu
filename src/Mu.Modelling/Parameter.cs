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
    using static Mu.Modelling.Parameter_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a named input to a feature request.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class Parameter
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified parameter.
        /// </summary>
        public static readonly Parameter Undefined = new Parameter();

        /// <summary>
        /// Initializes a new instance of the <see cref="Parameter"/> class.
        /// </summary>
        internal Parameter()
        {
        }

        /// <summary>
        /// Gets the single-line expression that supplies the default value, if specified.
        /// </summary>
        /// <value>The default expression or an empty snippet when none was provided.</value>
        [Descriptor("DefaultedTo")]
        [Traverse(Scope = TraverseScope.None)]
        public Snippet Default { get; internal set; } = Snippet.Empty;

        /// <summary>
        /// Gets the description of the parameter.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets a value indicating whether this parameter matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the name of the parameter.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Variable Name { get; internal set; } = Variable.Unnamed;

        /// <summary>
        /// Gets the C# type of the parameter.
        /// </summary>
        /// <value>The declared type symbol or an undefined symbol before configuration.</value>
        [Descriptor("OfType")]
        [Traverse(Scope = TraverseScope.None)]
        public Symbol Type { get; internal set; } = Symbol.Undefined;

        /// <summary>
        /// Creates a parameter from a name and a type.
        /// </summary>
        /// <param name="source">The name and type of the parameter.</param>
        /// <returns>The parameter with the supplied name and type.</returns>
        public static implicit operator Parameter((Variable Name, Symbol Type) source)
        {
            _ = source.Name.MustNotBeNull(message: ImplicitNameRequired);
            _ = source.Type.MustNotBeNull(message: ImplicitTypeRequired);

            return new Parameter()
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
                .IncludeIf(!Default.IsEmpty, nameof(Default), _ => Default.IsSingleLine, Default)
                .And(nameof(Name), _ => !Name.IsUnnamed, Name)
                .And(nameof(Type), _ => !Type.IsUndefined, Type)
                .Results;
        }
    }
}