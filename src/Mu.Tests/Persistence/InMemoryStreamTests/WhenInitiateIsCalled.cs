namespace Mu.Persistence.InMemoryStreamTests;

using Light.GuardClauses.Exceptions;
using Mu.Testing;

public sealed class WhenInitiateIsCalled
{
    [Test]
    [Arguments("facts", typeof(ArgumentNullException))]
    [Arguments("fact", typeof(ArgumentNullException))]
    [Arguments("identity", typeof(ArgumentDefaultException))]
    public async Task GivenInvalidInputThenIdentifiesTheArgumentWithoutWriting(string invalid, Type expected)
    {
        // Arrange
        var subject = new InMemoryStream<Guid>();
        Guid identity = invalid == nameof(identity) ? Guid.Empty : TestData.Identity;
        TestData.TestFact fact = invalid == nameof(fact) ? default! : new();
        TestData.TestFact[] facts = invalid == nameof(facts) ? default! : [new TestData.TestFact(), fact];

        // Act
        ArgumentException? error = await Assert.ThrowsAsync<ArgumentException>(() =>
            subject.Initiate(facts, identity, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error?.ParamName).IsEqualTo(invalid);
        _ = await Assert.That(await subject.Find(new(), CancellationToken.None)).IsEmpty();
    }

    [Test]
    public async Task GivenEmptyBatchThenRejectsTheWriteAndLeavesTheIdentityAvailable()
    {
        // Arrange
        var subject = new InMemoryStream<Guid>();
        TestData.TestFact[] facts = [];

        // Act
        ArgumentException? error = await Assert.ThrowsAsync<ArgumentException>(() =>
            subject.Initiate(facts, TestData.Identity, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(facts));
        _ = await subject.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);
        _ = await Assert.That(await subject.Find(new(), CancellationToken.None)).HasSingleItem();
    }

    [Test]
    public async Task GivenCanceledTokenThenCancelsWithoutWriting()
    {
        // Arrange
        var subject = new InMemoryStream<Guid>();
        var token = new CancellationToken(canceled: true);
        IEnumerable<TestData.TestFact> facts = Substitute.For<IEnumerable<TestData.TestFact>>();

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            subject.Initiate(facts, TestData.Identity, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(facts.ReceivedCalls()).IsEmpty();
        _ = await Assert.That(await subject.Find(new(), CancellationToken.None)).IsEmpty();
    }
}