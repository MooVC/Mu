namespace Mu.Auditing.Composition;

using Light.GuardClauses;
using SimpleInjector;
using static Mu.Auditing.Composition.ContainerExtensions_Resources;

public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Registers the default scope manager as a singleton when no other registration handles the service.
        /// </summary>
        /// <returns>The container with the scope manager registration.</returns>
        public Container RegisterScopeManager()
        {
            _ = container.MustNotBeNull(message: RegisterScopeManagerContainerRequired);

            container.RegisterConditional<IScopeManager, ScopeManager>(Lifestyle.Singleton, context => !context.Handled);

            return container;
        }
    }
}