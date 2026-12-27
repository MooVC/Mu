namespace Mu.Modelling
{
    using System;
    using Ardalis.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using MooVC.Syntax.Validation;
    using Valuify;
    using static Mu.Modelling.Identity_Resources;

    /// <summary>
    /// Specifies a unit's identity as a modelled component or a qualified type.
    /// </summary>
    [Valuify]
    public sealed partial class Identity
    {
        /// <summary>
        /// The default identity, which uses <see cref="Guid"/>.
        /// </summary>
        public static readonly Identity Default = new Identity();

        /// <summary>
        /// Initializes a new instance of the <see cref="Identity"/> class.
        /// </summary>
        internal Identity()
        {
        }

        /// <summary>
        /// Gets the identity component, or an undefined component when the identity uses a qualified type.
        /// </summary>
        /// <value>The modelled identity component, if one is defined.</value>
        public Component Component { get; internal set; } = Component.Undefined;

        /// <summary>
        /// Gets a value indicating whether a component defines the identity.
        /// </summary>
        /// <value><see langword="true"/> when a component has been supplied.</value>
        [Ignore]
        public bool IsComponent => Component != Component.Undefined;

        /// <summary>
        /// Gets a value indicating whether the identity uses the default definition.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Default"/>.</value>
        [Ignore]
        public bool IsDefault => this == Default;

        /// <summary>
        /// Gets a value indicating whether the identity uses a qualified type directly.
        /// </summary>
        /// <value><see langword="true"/> when the identity has no component.</value>
        [Ignore]
        public bool IsType => Component == Component.Undefined;

        /// <summary>
        /// Gets the type used when no identity component is specified.
        /// </summary>
        /// <value>The qualified identity type, which defaults to <see cref="Guid"/>.</value>
        public Qualification Type { get; internal set; } = typeof(Guid);

        /// <summary>
        /// Defines an identity using a domain component.
        /// </summary>
        /// <param name="component">The component representing the identity.</param>
        /// <returns>An identity backed by the supplied component.</returns>
        public static implicit operator Identity(Component component)
        {
            Guard.Against.Conversion<Component, Identity>(component);

            return new Identity()
            {
                Component = component,
            };
        }

        /// <summary>
        /// Extracts the component from an identity definition.
        /// </summary>
        /// <param name="identity">The identity to inspect.</param>
        /// <returns>The configured component, or an undefined component for a type-based identity.</returns>
        public static implicit operator Component(Identity identity)
        {
            Guard.Against.Conversion<Identity, Component>(identity);

            return identity.Component;
        }

        /// <summary>
        /// Defines an identity using an existing type.
        /// </summary>
        /// <param name="type">The qualified identity type.</param>
        /// <returns>An identity backed by the supplied type.</returns>
        public static implicit operator Identity(Qualification type)
        {
            Guard.Against.Conversion<Qualification, Identity>(type);

            return new Identity()
            {
                Type = type,
            };
        }

        /// <summary>
        /// Extracts the type qualification stored on an identity.
        /// </summary>
        /// <param name="identity">The identity to inspect.</param>
        /// <returns>The stored type qualification, which defaults to the qualification of <see cref="Guid"/>.</returns>
        public static implicit operator Qualification(Identity identity)
        {
            Guard.Against.Conversion<Identity, Qualification>(identity);

            return identity.Type;
        }

        /// <summary>
        /// Resolves the type symbol used in generated identity declarations.
        /// </summary>
        /// <param name="namespace">The namespace that contains the identity component.</param>
        /// <returns>The component's qualified name or the explicitly selected identity type.</returns>
        public Symbol GetSymbol(Qualifier @namespace)
        {
            _ = Guard.Against.Null(@namespace, message: GetSymbolNamespaceRequired);

            if (IsComponent)
            {
                return (Component.Name, Qualifier: @namespace);
            }

            return Type;
        }
    }
}