namespace Muify.ModelGeneratorTests;

using Mu.Modelling.Behavior;
using Mu.Modelling.Services;

public sealed partial class WhenInitializeIsCalled
{
    private sealed class ConfiguredAllocator
        : IAllocator<Guid>
    {
        private readonly Guid _identity;

        public ConfiguredAllocator(Guid identity)
        {
            _identity = identity;
        }

        public ValueTask<Guid> Allocate<TUseCase>(TUseCase useCase, CancellationToken cancellationToken)
            where TUseCase : UseCase
        {
            return ValueTask.FromResult(_identity);
        }

        public ValueTask Confirm(Guid identity, CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask Surrender(Guid identity, CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }
    }
}