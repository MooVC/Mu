namespace Mu.Persistence.IdempotencyHandlerTests;

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using Mu.Modelling.Services;
using Mu.Persistence.Configuration;
using Mu.Testing;
using Mutation = Mu.Testing.TestData.TestCreational;
using Subject = Mu.Persistence.IdempotencyHandler<Mu.Testing.TestData.TestAggregate, System.Guid, Mu.Testing.TestData.TestCreational, System.Guid>;

public sealed class WhenHandleIsCalled
{
    private readonly IHttpContextAccessor _accessor = Substitute.For<IHttpContextAccessor>();
    private readonly IHandler<Mutation, Guid> _next = Substitute.For<IHandler<Mutation, Guid>>();
    private readonly Mutation _request = new(TestData.Identity, TestData.ProposedAt);
    private readonly InMemoryStream<Guid> _stream = new();

    [Test]
    public async Task GivenNullIntentThenIdentifiesTheArgument()
    {
        // Arrange
        Subject subject = Create();
        Intent<Mutation> intent = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Handle(intent, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(intent));
        _ = await Assert.That(error!.Message).StartsWith(IdempotencyHandler_Resources.HandleIntentRequired);
    }

    [Test]
    public async Task GivenCanceledAttemptThenSkipsTheHandler()
    {
        // Arrange
        Subject subject = Create();
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.Handle(IntentFor(_request), token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(_next.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenAnotherAttemptThenReplaysOnlyTheResultAndUsesTheCurrentLedger()
    {
        // Arrange
        Subject subject = Create();
        Intent<Mutation> first = IntentFor(_request);
        var retry = new Intent<Mutation>(TestData.CreateLedger(correlation: TestData.AlternateIdentity), _request with { });

        // Act
        Outcome<Guid> original = await subject.Handle(first, CancellationToken.None);
        Outcome<Guid> replay = await subject.Handle(retry, CancellationToken.None);

        // Assert
        _ = await Assert.That(replay.Result.Value).IsEqualTo(original.Result.Value);
        _ = await Assert.That(replay.Ledger.Correlation).IsEqualTo(retry.Ledger.Correlation);
        _ = await Assert.That(replay.Ledger.Causation).IsEqualTo(_request.Identity);
        _ = await Assert.That(_next.ReceivedCalls()).HasSingleItem();
    }

    [Test]
    public async Task GivenChangedPayloadThenRejectsReuseOfTheIdentity()
    {
        // Arrange
        Subject subject = Create();
        Intent<Mutation> changed = IntentFor(_request with { Value = TestData.AlternateValue });
        _ = await subject.Handle(IntentFor(_request), CancellationToken.None);

        // Act
        IdempotencyConflictException? error = await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            subject.Handle(changed, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.Identity).IsEqualTo(_request.Identity);
        _ = await Assert.That(_next.ReceivedCalls()).HasSingleItem();
    }

    [Test]
    [Arguments("tenant", "second", "issuer")]
    [Arguments("other", "first", "issuer")]
    [Arguments("tenant", "first", "other")]
    public async Task GivenDifferentTrustedCallersThenTheirResultsAreIndependent(string tenant, string caller, string issuer)
    {
        // Arrange
        Subject subject = Create();
        Intent<Mutation> intent = IntentFor(_request);
        var context = new DefaultHttpContext { User = Principal("tenant", "first", "issuer") };
        _ = _accessor.HttpContext.Returns(context);
        Outcome<Guid> first = await subject.Handle(intent, CancellationToken.None);

        // Act
        context.User = Principal(tenant, caller, issuer);
        Outcome<Guid> second = await subject.Handle(intent, CancellationToken.None);
        Outcome<Guid> replay = await subject.Handle(intent, CancellationToken.None);

        // Assert
        _ = await Assert.That(second.Result.Value).IsNotEqualTo(first.Result.Value);
        _ = await Assert.That(replay.Result.Value).IsEqualTo(second.Result.Value);
        _ = await Assert.That(_next.ReceivedCalls().Count()).IsEqualTo(2);
    }

    [Test]
    [Arguments("tid")]
    [Arguments("tenant_id")]
    [Arguments("http://schemas.microsoft.com/identity/claims/tenantid")]
    public async Task GivenALeadingAnonymousIdentityThenUsesTheAuthenticatedTenant(string claim)
    {
        // Arrange
        Subject subject = Create();
        Intent<Mutation> intent = IntentFor(_request);
        var context = new DefaultHttpContext();
        _ = _accessor.HttpContext.Returns(context);
        Outcome<Guid> anonymous = await subject.Handle(intent, CancellationToken.None);

        // Act
        context.User = Caller("first");
        Outcome<Guid> first = await subject.Handle(intent, CancellationToken.None);
        context.User = Caller("second");
        Outcome<Guid> second = await subject.Handle(intent, CancellationToken.None);

        // Assert
        _ = await Assert.That(first.Result.Value).IsNotEqualTo(anonymous.Result.Value);
        _ = await Assert.That(second.Result.Value).IsNotEqualTo(first.Result.Value);
        _ = await Assert.That(_next.ReceivedCalls().Count()).IsEqualTo(3);

        ClaimsPrincipal Caller(string tenant)
        {
            Claim[] claims = [new(claim, tenant), new(ClaimTypes.NameIdentifier, "caller")];

            return new ClaimsPrincipal([new ClaimsIdentity(), new ClaimsIdentity(claims, "test")]);
        }
    }

    [Test]
    public async Task GivenMultipleAuthenticatedIdentitiesThenRequiresAnExplicitResolver()
    {
        // Arrange
        ClaimsPrincipal user = Principal("tenant", "first", "issuer");
        user.AddIdentities(Principal("tenant", "second", "issuer").Identities);
        _ = _accessor.HttpContext.Returns(new DefaultHttpContext { User = user });
        Subject subject = Create();

        // Act
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => subject.Handle(IntentFor(_request), CancellationToken.None));

        // Assert
        _ = await Assert.That(_next.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenAuthenticatedCallerWithoutSubjectThenRejectsTheAttempt()
    {
        // Arrange
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity("test")) };
        _ = _accessor.HttpContext.Returns(context);
        Subject subject = Create();

        // Act
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => subject.Handle(IntentFor(_request), CancellationToken.None));

        // Assert
        _ = await Assert.That(_next.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenRevokedAccessThenChecksPermissionBeforeReturningAStoredResult()
    {
        // Arrange
        bool authorized = true;

        var options = new IdempotencyOptions
        {
            ResolveScope = (_, _) => authorized ? ValueTask.FromResult("caller") : throw new UnauthorizedAccessException(),
        };

        Subject subject = Create(options);
        Intent<Mutation> intent = IntentFor(_request);
        _ = await subject.Handle(intent, CancellationToken.None);
        authorized = false;

        // Act
        _ = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => subject.Handle(intent, CancellationToken.None));

        // Assert
        _ = await Assert.That(_next.ReceivedCalls()).HasSingleItem();
    }

    [Test]
    public async Task GivenAnUncoordinatedStreamThenDoesNotInventASeparateCache()
    {
        // Arrange
        Subject subject = Create(stream: Substitute.For<IStream<Guid>>());
        Intent<Mutation> intent = IntentFor(_request);

        // Act
        _ = await subject.Handle(intent, CancellationToken.None);
        _ = await subject.Handle(intent, CancellationToken.None);

        // Assert
        _ = await Assert.That(_next.ReceivedCalls().Count()).IsEqualTo(2);
    }

    private static Intent<Mutation> IntentFor(Mutation request)
    {
        return new(TestData.CreateLedger(), request);
    }

    private static ClaimsPrincipal Principal(string tenant, string caller, string issuer)
    {
        Claim[] claims =
        [
            new("tid", tenant),
            new("sub", caller, ClaimValueTypes.String, issuer),
        ];

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private Subject Create(IdempotencyOptions? options = null, IStream<Guid>? stream = null)
    {
        var store = new WriteStore<TestData.TestAggregate, Guid>(stream ?? _stream, Substitute.For<ITransform<TestData.TestAggregate>>());

        _ = _next.Handle(Arg.Any<Intent<Mutation>>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(call.Arg<Intent<Mutation>>().Yields<Guid>(Guid.NewGuid())));

        return new Subject(store, options ?? new(), _accessor, _next);
    }
}