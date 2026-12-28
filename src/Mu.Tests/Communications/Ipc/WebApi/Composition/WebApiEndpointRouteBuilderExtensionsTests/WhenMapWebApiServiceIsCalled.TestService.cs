namespace Mu.Communications.Ipc.WebApi.Composition.WebApiEndpointRouteBuilderExtensionsTests;

using Mu.Persistence;

public sealed partial class WhenMapWebApiServiceIsCalled
{
    private sealed class TestService(Guid identity)
    {
        public Task<Result<string>> Reject()
        {
            return Task.FromException<Result<string>>(new IdempotencyConflictException(identity));
        }
    }
}