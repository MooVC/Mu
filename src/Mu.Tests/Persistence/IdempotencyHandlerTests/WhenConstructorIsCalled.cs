namespace Mu.Persistence.IdempotencyHandlerTests;

using Microsoft.AspNetCore.Http;
using Mu.Communications.Mediation;
using Mu.Persistence.Configuration;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("store")]
    [Arguments("options")]
    [Arguments("accessor")]
    [Arguments("next")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IWriteStore<TestData.TestAggregate, Guid> store = missing == nameof(store) ? default! : Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();
        IdempotencyOptions options = missing == nameof(options) ? default! : new();
        IHttpContextAccessor accessor = missing == nameof(accessor) ? default! : Substitute.For<IHttpContextAccessor>();
        IHandler<TestData.TestCreational, Guid> next = missing == nameof(next) ? default! : Substitute.For<IHandler<TestData.TestCreational, Guid>>();

        string expected = missing switch
        {
            nameof(store) => IdempotencyHandler_Resources.ConstructorStoreRequired,
            nameof(options) => IdempotencyHandler_Resources.ConstructorOptionsRequired,
            nameof(accessor) => IdempotencyHandler_Resources.ConstructorAccessorRequired,
            _ => IdempotencyHandler_Resources.ConstructorNextRequired,
        };

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new IdempotencyHandler<TestData.TestAggregate, Guid, TestData.TestCreational, Guid>(store, options, accessor, next));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }
}