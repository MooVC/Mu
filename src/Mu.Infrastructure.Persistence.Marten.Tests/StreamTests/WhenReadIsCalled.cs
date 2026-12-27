namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using Mu.Communications.Messaging;
using Mu.Modelling.State;
using Mu.Persistence;
using IEvent = JasperFx.Events.IEvent;

public sealed class WhenReadIsCalled
{
    private const long Version = 3;

    private static readonly Guid _account = Guid.NewGuid();
    private static readonly Account.Credited _credit = new(25, Guid.NewGuid(), DateTimeOffset.UnixEpoch);
    private static readonly string _key = new Keys<Guid>(Account.Category, converter: null).Encode(_account);

    private static readonly Fact _stored = new(
        Account.CreditAlias,
        _credit.Proposed.AddSeconds(1),
        _credit.Identity,
        _credit.Proposed,
        JsonSerializer.SerializeToElement(_credit));

    [Test]
    [Arguments("rows")]
    [Arguments("options")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out _);
        IReadOnlyList<IEvent> rows = missing == nameof(rows) ? default! : [];
        IStream<Guid>.FindOptions options = missing == nameof(options) ? default! : new();

        string expected = missing == nameof(rows)
            ? Stream_Resources.ReadRowsRequired
            : Stream_Resources.FindOptionsRequired;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => subject.Read(rows, options, CancellationToken.None));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }

    [Test]
    public async Task GivenCancellationDuringTheFirstEventThenStopsBeforeReadingTheSecond()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        Stream<Account, Guid> subject = TestStream.Create(out _);
        IEvent first = CreateRow(_stored, _key);
        IEvent second = Substitute.For<IEvent>();

        _ = first.Version.Returns(_ =>
        {
            source.Cancel();

            return Version;
        });

        // Act
        OperationCanceledException error = Assert.Throws<OperationCanceledException>(() =>
            subject.Read([first, second], new(), source.Token));

        // Assert
        _ = await Assert.That(error.CancellationToken).IsEqualTo(source.Token);
        _ = await Assert.That(second.ReceivedCalls()).IsEmpty();
    }

    [Test]
    [Arguments("envelope")]
    [Arguments(nameof(IEvent.StreamKey))]
    [Arguments(nameof(Fact.Data))]
    [Arguments(nameof(Fact.Identity))]
    [Arguments(nameof(Fact.Proposed))]
    public async Task GivenInvalidRowThenIdentifiesTheRevision(string invalid)
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out _);

        object data = invalid switch
        {
            "envelope" => _credit,
            nameof(IEvent.StreamKey) => _stored,
            nameof(Fact.Data) => _stored with { Data = JsonSerializer.SerializeToElement<Account.Credited?>(null) },
            nameof(Fact.Identity) => _stored with { Identity = _account },
            nameof(Fact.Proposed) => _stored with { Proposed = _stored.Proposed.AddTicks(1) },
            _ => throw new ArgumentOutOfRangeException(nameof(invalid)),
        };

        IEvent row = CreateRow(data, invalid == nameof(IEvent.StreamKey) ? null : _key);

        // Act
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => subject.Read([row], new(), CancellationToken.None));

        // Assert
        _ = await Assert.That(error.Message).Contains(Version.ToString(CultureInfo.InvariantCulture));
    }

    [Test]
    public async Task GivenUnknownAliasThenIdentifiesTheAlias()
    {
        // Arrange
        const string alias = "unregistered";
        Stream<Account, Guid> subject = TestStream.Create(out _);
        IEvent row = CreateRow(_stored with { Alias = alias }, _key);

        // Act
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => subject.Read([row], new(), CancellationToken.None));

        // Assert
        _ = await Assert.That(error.Message).Contains(alias);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenValidRowThenPreservesTheFactOriginAndCommitTime(bool wildcard)
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out _);
        var options = new IStream<Guid>.FindOptions(Identity: wildcard ? Guid.Empty : _account);
        IEvent row = CreateRow(_stored, _key);

        // Act
        ImmutableArray<Event> events = subject.Read([row], options, CancellationToken.None);

        // Assert
        Event persisted = await Assert.That(events).HasSingleItem();
        var result = (Event<Account.Credited, Guid>)persisted;
        _ = await Assert.That(result.Fact).IsEqualTo(_credit);
        _ = await Assert.That(result.Origin).IsEqualTo(new Reference<Guid>(_account, Version));
        _ = await Assert.That(result.CommittedAt).IsEqualTo(_stored.CommittedAt);
    }

    private static IEvent CreateRow(object data, string? key)
    {
        IEvent row = Substitute.For<IEvent>();
        _ = row.Data.Returns(data);
        _ = row.StreamKey.Returns(key);
        _ = row.Version.Returns(Version);

        return row;
    }
}