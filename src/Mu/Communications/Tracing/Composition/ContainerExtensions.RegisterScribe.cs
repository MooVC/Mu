namespace Mu.Communications.Tracing.Composition;

using Light.GuardClauses;
using SimpleInjector;
using static Mu.Communications.Tracing.Composition.ContainerExtensions_Resources;

/// <summary>
/// Registers trace management services with the container.
/// </summary>
public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Registers the default singleton scribe unless another registration already handles the service.
        /// </summary>
        /// <returns>The container with tracing configured.</returns>
        public Container RegisterScribe()
        {
            _ = container.MustNotBeNull(message: RegisterScribeContainerRequired);

            container.RegisterConditional<IScribe, Scribe>(Lifestyle.Singleton, context => !context.Handled);

            return container;
        }
    }
}