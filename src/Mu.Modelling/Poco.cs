namespace Mu.Modelling
{
    using System.Collections.Immutable;
    using Fluentify;
    using Graphify;
    using MooVC.Syntax.CSharp;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Describes a data type inspected for serialization or configuration code generation.
    /// </summary>
    [Fluentify]
    [Valuify]
    internal sealed partial class Poco
    {
        /// <summary>
        /// Represents an unspecified data type.
        /// </summary>
        public static readonly Poco Undefined = new Poco();

        /// <summary>
        /// Gets or sets the properties included in the data contract.
        /// </summary>
        /// <value>An immutable collection of attribute definitions, empty by default.</value>
        public ImmutableArray<Attribute> Attributes { get; set; } = ImmutableArray<Attribute>.Empty;

        /// <summary>
        /// Gets or sets the declaration form and modifiers of the type.
        /// </summary>
        /// <value>The type declaration flags, initially unset.</value>
        public Characteristics Characteristics { get; set; } = Characteristics.Undefined;

        /// <summary>
        /// Gets or sets the enclosing declarations needed to reproduce a nested type.
        /// </summary>
        /// <value>An immutable collection of enclosing types, empty by default.</value>
        [Traverse(Scope = TraverseScope.None)]
        public ImmutableArray<Poco> ContainingTypes { get; set; } = ImmutableArray<Poco>.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the type declares a base other than object.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool HasBase { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the type already supplies a serialization binder.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool HasBinder { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the domain assembly already binds the type.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool HasDomainBinder { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the type inherits the framework options base.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool HasOptionsBase { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the type can be constructed without arguments.
        /// </summary>
        /// <value>A flag that defaults to <see langword="true"/>.</value>
        public bool HasParameterlessConstructor { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the generated code can access the type.
        /// </summary>
        /// <value>A flag that defaults to <see langword="true"/>.</value>
        public bool IsAccessible { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the declaration permits a generated partial definition.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool IsPartial { get; set; }

        /// <summary>
        /// Gets a value indicating whether this data type matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        public bool IsUndefined => this == Undefined;

        /// <summary>
        /// Gets or sets the qualified name of the data type.
        /// </summary>
        /// <value>The qualified type name or an unnamed value when no matching type was found.</value>
        public Qualification Qualification { get; set; } = Qualification.Unnamed;
    }
}