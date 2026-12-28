namespace Mu.Persistence.Composition.ContainerExtensionsTests;

using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;

public sealed partial class WhenRegisterWriteStoreIsCalled
{
    private sealed class CountingHandler<TUseCase> : IHandler<TUseCase, int>
        where TUseCase : UseCase
    {
        internal int Executions { get; private set; }

        public Task<Outcome<int>> Handle(Intent<TUseCase> intent, CancellationToken cancellationToken)
        {
            Executions++;

            return Task.FromResult(intent.Yields<int>(Executions));
        }
    }
}