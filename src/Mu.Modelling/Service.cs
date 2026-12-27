namespace Mu.Modelling
{
    using Fluentify;
    using MooVC.Syntax.CSharp;
    using Valuify;
    using Ignore = Valuify.IgnoreAttribute;

    /// <summary>
    /// Identifies a service implementation available to generated registrations.
    /// </summary>
    [Fluentify]
    [Valuify]
    internal sealed partial class Service
    {
        /// <summary>
        /// Represents an unspecified service.
        /// </summary>
        public static readonly Service Undefined = new Service();

        /// <summary>
        /// Gets or sets the qualified name of the implementation.
        /// </summary>
        /// <value>The qualified type name or an unnamed value when no matching type was found.</value>
        public Qualification Definition { get; set; } = Qualification.Unnamed;

        /// <summary>
        /// Gets or sets a value indicating whether the service already supplies its own registrar.
        /// </summary>
        /// <value>A flag that defaults to <see langword="true"/>.</value>
        public bool HasRegistrar { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the service can be extended with another partial declaration.
        /// </summary>
        /// <value>A flag that defaults to <see langword="false"/>.</value>
        public bool IsPartial { get; set; }

        /// <summary>
        /// Gets a value indicating whether this service matches <see cref="Undefined"/>.
        /// </summary>
        /// <value><see langword="true"/> when the definition equals <see cref="Undefined"/>.</value>
        [Ignore]
        public bool IsUndefined => this == Undefined;
    }
}