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
    using static Mu.Modelling.Attribute_Resources;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a named, typed property of a unit, component or view.
    /// </summary>
    [Fluentify]
    [Valuify]
    public sealed partial class Attribute
        : IValidatableObject
    {
        /// <summary>
        /// Represents an unspecified attribute.
        /// </summary>
        public static readonly Attribute Undefined = new Attribute();

        /// <summary>
        /// Initializes a new instance of the <see cref="Attribute"/> class.
        /// </summary>
        internal Attribute()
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
        /// Gets the description of the attribute.
        /// </summary>
        /// <value>The supplied text or an empty description when none was provided.</value>
        [Descriptor("DescribedAs")]
        [Traverse(Scope = TraverseScope.None)]
        public Description Description { get; internal set; } = Description.Undescribed;

        /// <summary>
        /// Gets a value indicating whether this attribute matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        [Traverse(Scope = TraverseScope.None)]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets the name of the attribute.
        /// </summary>
        /// <value>The declared name or an unnamed value before configuration.</value>
        [Descriptor("Named")]
        [Traverse(Scope = TraverseScope.None)]
        public Name Name { get; internal set; } = Name.Unnamed;

        /// <summary>
        /// Gets the C# type of the attribute.
        /// </summary>
        /// <value>The declared type symbol or an undefined symbol before configuration.</value>
        [Descriptor("OfType")]
        [Traverse(Scope = TraverseScope.None)]
        public Symbol Type { get; internal set; } = Symbol.Undefined;

        /// <summary>
        /// Creates an attribute from a name and a type.
        /// </summary>
        /// <param name="source">The name and type of the attribute.</param>
        /// <returns>The attribute with the supplied name and type.</returns>
        public static implicit operator Attribute((Name Name, Symbol Type) source)
        {
            _ = source.Name.MustNotBeNull(message: ImplicitNameRequired);
            _ = source.Type.MustNotBeNull(message: ImplicitTypeRequired);

            return new Attribute()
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