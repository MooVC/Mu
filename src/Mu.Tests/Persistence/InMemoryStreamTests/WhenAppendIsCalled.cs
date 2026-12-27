namespace Mu.Persistence.InMemoryStreamTests;

using Light.GuardClauses.Exceptions;
using Mu.Modelling.State;
using Mu.Testing;

public sealed class WhenAppendIsCalled
{
    private const ulong FirstRevision = 1;

    [Test]
    [Arguments("facts", typeof(ArgumentNullException))]
    [Arguments("fact", typeof(ArgumentNullException))]
    [Arguments("identity", typeof(ArgumentDefaultException))]
    [Arguments("revision", typeof(ArgumentOutOfRangeException))]
    public async Task GivenInvalidInputThenIdentifiesTheArgumentWithoutWriting(string invalid, Type expected)
    {
        // Arrange
        var subject = new InMemoryStream<Guid>();
        DateTimeOffset initial = await subject.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);
        Revision revision = invalid == nameof(revision) ? default : new(initial, FirstRevision);
        Guid identity = invalid == nameof(identity) ? Guid.Empty : TestData.Identity;
        TestData.TestFact fact = invalid == nameof(fact) ? default! : new();
        TestData.TestFact[] facts = invalid == nameof(facts) ? default! : [new TestData.TestFact(), fact];

        // Act
        ArgumentException? error = await Assert.ThrowsAsync<ArgumentException>(() =>
            subject.Append(facts, identity, revision, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error?.ParamName).IsEqualTo(invalid);
        _ = await Assert.That(await subject.Find(new(), CancellationToken.None)).HasSingleItem();
    }

    [Test]
    public async Task GivenCanceledTokenThenCancelsWithoutWriting()
    {
        // Arrange
        var subject = new InMemoryStream<Guid>();
        DateTimeOffset initial = await subject.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);
        var revision = new Revision(initial, FirstRevision);
        var token = new CancellationToken(canceled: true);
        IEnumerable<TestData.TestFact> facts = Substitute.For<IEnumerable<TestData.TestFact>>();

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            subject.Append(facts, TestData.Identity, revision, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(facts.ReceivedCalls()).IsEmpty();
        _ = await Assert.That(await subject.Find(new(), CancellationToken.None)).HasSingleItem();
    }

    [Test]
    public async Task GivenUninitiatedStreamThenRejectsTheAppend()
    {
        // Arrange
        var subject = new InMemoryStream<Guid>();
        var revision = new Revision(TestData.CommittedAt, FirstRevision);

        // Act
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            subject.Append([new TestData.TestFact()], TestData.Identity, revision, CancellationToken.None));

        // Assert
        _ = await Assert.That(await subject.Find(new(), CancellationToken.None)).IsEmpty();
    }
}