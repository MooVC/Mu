namespace Mu.Persistence.Composition.ContainerExtensionsTests;

using Mu.Modelling.State;
using Mu.Testing;

public sealed partial class WhenRegisterWriteStoreIsCalled
{
    private sealed class ExternalStore : IWriteStore<TestData.TestAggregate, Guid>, IIdempotencyStore
    {
        private readonly InMemoryStream<Guid> _coordinator = new();

        internal List<IdempotencyRequest> Requests { get; } = [];

        public Task<Result<TResult>> Execute<TResult>(
            IdempotencyRequest request,
            Func<CancellationToken, Task<Result<TResult>>> execute,
            CancellationToken cancellationToken)
            where TResult : notnull
        {
            Requests.Add(request);

            return _coordinator.Execute(request, execute, cancellationToken);
        }

        public Task<TestData.TestAggregate?> Get(Guid identity, ulong revision, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<Revision> Save(TestData.TestAggregate aggregate, Guid identity, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}