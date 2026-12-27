namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Text.Json;
using global::Marten;
using Light.GuardClauses.Exceptions;
using Mu.Modelling.State;
using DomainFact = Mu.Modelling.Behavior.Fact;

public sealed class WhenWriteIsCalled
{
    private const int Amount = 10;
    private static readonly Revision _first = new(DateTimeOffset.UnixEpoch, 1);

    [Test]
    [Arguments(false, "facts", typeof(ArgumentNullException))]
    [Arguments(true, "facts", typeof(ArgumentNullException))]
    [Arguments(false, "fact", typeof(ArgumentNullException))]
    [Arguments(true, "fact", typeof(ArgumentNullException))]
    [Arguments(false, "identity", typeof(ArgumentDefaultException))]
    [Arguments(true, "identity", typeof(ArgumentDefaultException))]
    [Arguments(true, "revision", typeof(ArgumentOutOfRangeException))]
    public async Task GivenInvalidInputThenIdentifiesTheArgumentBeforeOpeningASession(bool append, string invalid, Type expected)
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        Guid identity = invalid == nameof(identity) ? Guid.Empty : Guid.NewGuid();
        Revision revision = invalid == nameof(revision) ? default : _first;
        DomainFact fact = invalid == nameof(fact) ? default! : new Account.Credited(Amount);
        DomainFact[] facts = invalid == nameof(facts) ? default! : [new Account.Credited(Amount), fact];

        // Act
        ArgumentException? error = await Assert.ThrowsAsync<ArgumentException>(() => append
            ? subject.Append(facts, identity, revision, CancellationToken.None)
            : subject.Initiate(facts, identity, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error?.ParamName).IsEqualTo(invalid);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenCanceledTokenThenCancelsWithoutReadingFactsOrOpeningASession(bool append)
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        Guid identity = Guid.NewGuid();
        var token = new CancellationToken(canceled: true);
        IEnumerable<DomainFact> facts = Substitute.For<IEnumerable<DomainFact>>();

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => append
            ? subject.Append(facts, identity, _first, token)
            : subject.Initiate(facts, identity, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(facts.ReceivedCalls()).IsEmpty();
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenEmptyInitialBatchThenRejectsTheFactsBeforeOpeningASession()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        DomainFact[] facts = [];

        // Act
        ArgumentException? error = await Assert.ThrowsAsync<ArgumentException>(() =>
            subject.Initiate(facts, Guid.NewGuid(), CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(facts));
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenUnregisteredFactThenRejectsItBeforeOpeningASession()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        var fact = new Account.Incompatible();

        // Act
        ArgumentException? error = await Assert.ThrowsAsync<ArgumentException>(() =>
            subject.Initiate([fact], Guid.NewGuid(), CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(fact));
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenFactThatLosesItsMetadataThenRejectsItBeforeOpeningASession()
    {
        // Arrange
        var facts = new Dictionary<string, Type> { [Account.CreditAlias] = typeof(Account.Incompatible) };
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents, facts);

        // Act
        _ = await Assert.ThrowsAsync<JsonException>(() =>
            subject.Initiate([new Account.Incompatible()], Guid.NewGuid(), CancellationToken.None));

        // Assert
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }
}