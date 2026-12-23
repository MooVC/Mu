namespace Mu.Persistence.WriteStoreTests;

using Mu.Modelling.Services;
using Mu.Testing;

public sealed class WhenGetIsCalled
{
    [Test]
    public async Task GivenUnspecifiedIdentityThenReturnsNullWithoutReadingAllStreams()
    {
        // Arrange
        IStream<Guid> stream = Substitute.For<IStream<Guid>>();
        var replay = new Transform<TestData.TestAggregate, TestData.TestFact>([new TestData.TestTransform()]);
        var subject = new WriteStore<TestData.TestAggregate, Guid>(stream, replay);

        // Act
        TestData.TestAggregate? result = await subject.Get(Guid.Empty, ulong.MaxValue, CancellationToken.None);

        // Assert
        _ = await Assert.That(result).IsNull();
        _ = await stream.DidNotReceive().Find(Arg.Any<IStream<Guid>.FindOptions>(), Arg.Any<CancellationToken>());
    }
}