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

    [Test]
    public async Task GivenZeroRevisionThenRejectsTheRevisionBeforeReadingTheStream()
    {
        // Arrange
        const ulong revision = 0;
        IStream<Guid> stream = Substitute.For<IStream<Guid>>();
        var subject = new WriteStore<TestData.TestAggregate, Guid>(stream, Substitute.For<ITransform<TestData.TestAggregate>>());

        // Act
        ArgumentOutOfRangeException? error = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            subject.Get(TestData.Identity, revision, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(revision));
        _ = await Assert.That(error!.Message).StartsWith(WriteStore_Resources.GetRevisionRequired);
        _ = await Assert.That(stream.ReceivedCalls()).IsEmpty();
    }
}