namespace Mu.Modelling
{
    using System.Collections.Immutable;
    using Fluentify;
    using MooVC.Syntax.CSharp;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <content>Describes the implementation discovered for a unit.</content>
    public partial class Unit
    {
        /// <summary>
        /// Identifies aggregate members and registrations available to generated domain code.
        /// </summary>
        [Fluentify]
        [Valuify]
        internal sealed partial class Semantics
        {
            /// <summary>
            /// Represents a case where the unit is outside the current generation scope.
            /// </summary>
            public static readonly Semantics OutOfScope = new Semantics();

            /// <summary>
            /// Gets or sets the service that allocates aggregate identities.
            /// </summary>
            /// <value>The allocator registration details, or an undefined service when no allocator was found.</value>
            public Service Allocator { get; set; } = Service.Undefined;

            /// <summary>
            /// Gets or sets a value indicating whether the type already derives from the aggregate base.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasBase { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the aggregate already supplies a serialization binder.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasBinder { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the aggregate supplies its own registrar.
            /// </summary>
            /// <value>A flag that defaults to <see langword="true"/>.</value>
            public bool HasRegistrar { get; set; } = true;

            /// <summary>
            /// Gets or sets a value indicating whether the aggregate can be extended with another partial declaration.
            /// </summary>
            /// <value>A flag that defaults to <see langword="false"/>.</value>
            public bool IsPartial { get; set; }

            /// <summary>
            /// Gets a value indicating whether this metadata matches <see cref="OutOfScope"/>.
            /// </summary>
            /// <value><see langword="true"/> when the generator can skip this metadata.</value>
            [Ignore]
            public bool IsOutOfScope => this == OutOfScope;

            /// <summary>
            /// Gets or sets the registrars discovered in the unit namespace.
            /// </summary>
            /// <value>An immutable collection of registrar types, empty by default.</value>
            public ImmutableArray<Qualification> Registrars { get; set; } = ImmutableArray<Qualification>.Empty;
        }
    }
}