namespace Mu.Auditing.AuditHandlerTests;

using Mu.Auditing.Configuration;
using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed class WhenHandleIsCalled
{
    [Test]
    public async Task GivenCanceledTokenThenReportsCancellation()
    {
        // Arrange
        var subject = new AuditHandler<TestData.TestMutation, string>(
            Substitute.For<IAuditor>(),
            new AuditOptions(),
            Substitute.For<IScopeManager>(),
            Substitute.For<IHandler<TestData.TestMutation, string>>());

        var intent = new Intent<TestData.TestMutation>(TestData.CreateLedger(), new TestData.TestMutation());
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.Handle(intent, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    [Test]
    [Arguments(false, nameof(AuditOperationScope.All), Scope.Internal, true)]
    [Arguments(false, nameof(AuditOperationScope.All), Scope.External, true)]
    [Arguments(false, nameof(AuditOperationScope.External), Scope.Internal, false)]
    [Arguments(false, nameof(AuditOperationScope.External), Scope.External, true)]
    [Arguments(true, nameof(AuditOperationScope.All), Scope.Internal, true)]
    [Arguments(true, nameof(AuditOperationScope.All), Scope.External, true)]
    [Arguments(true, nameof(AuditOperationScope.External), Scope.Internal, false)]
    [Arguments(true, nameof(AuditOperationScope.External), Scope.External, true)]
    public async Task GivenAnOperationSelectionWhenItsScopeMatchesThenAuditingFollowsTheConfiguredPolicy(bool isMutational, string selectedScope, Scope scope, bool expectedAudit)
    {
        // Arrange
        const int expectedCalls = 1;
        IAuditor auditor = Substitute.For<IAuditor>();
        IScopeManager manager = Substitute.For<IScopeManager>();
        _ = manager.Scope.Returns(scope);
        IHandler<UseCase, string> next = Substitute.For<IHandler<UseCase, string>>();
        UseCase useCase = isMutational ? new TestData.TestMutation() : new TestQuery();
        var intent = new Intent<UseCase>(TestData.CreateLedger(), TestData.PreparedAt, useCase);
        Outcome<string> outcome = intent.Yields<string>(TestData.ResultValue);
        var operation = new AuditOperationScope(selectedScope);
        var options = new AuditOptions { Mutational = operation, NonMutational = operation };
        _ = next.Handle(intent, CancellationToken.None).Returns(Task.FromResult(outcome));
        _ = auditor.Capture(intent, CancellationToken.None).Returns(Task.FromResult(TestData.Identity));
        var subject = new AuditHandler<UseCase, string>(auditor, options, manager, next);

        // Act
        Outcome<string> result = await subject.Handle(intent, CancellationToken.None);

        // Assert
        _ = await Assert.That(result).IsSameReferenceAs(outcome);
        _ = await next.Received(expectedCalls).Handle(intent, CancellationToken.None);
        _ = await auditor.Received(expectedAudit ? expectedCalls : 0).Capture(intent, CancellationToken.None);
        await auditor.Received(expectedAudit ? expectedCalls : 0).Complete(TestData.Identity, outcome, CancellationToken.None);
    }

    [Test]
    public async Task GivenNullIntentThenRejectsItBeforeCheckingScopeOrCapturingTheOperation()
    {
        // Arrange
        IAuditor auditor = Substitute.For<IAuditor>();
        IScopeManager manager = Substitute.For<IScopeManager>();
        IHandler<TestData.TestMutation, string> next = Substitute.For<IHandler<TestData.TestMutation, string>>();
        var subject = new AuditHandler<TestData.TestMutation, string>(auditor, new AuditOptions(), manager, next);
        Intent<TestData.TestMutation> intent = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Handle(intent, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(intent));
        _ = await Assert.That(error!.Message).StartsWith(AuditHandler_Resources.HandleIntentRequired);
        _ = await Assert.That(manager.ReceivedCalls()).IsEmpty();
        _ = await Assert.That(auditor.ReceivedCalls()).IsEmpty();
        _ = await Assert.That(next.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenNextHandlerSucceedsThenCaptureAndCompleteAreCalled()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        IAuditor auditor = Substitute.For<IAuditor>();
        IHandler<TestData.TestMutation, string> next = Substitute.For<IHandler<TestData.TestMutation, string>>();
        var intent = new Intent<TestData.TestMutation>(TestData.CreateLedger(), TestData.PreparedAt, new TestData.TestMutation());
        Outcome<string> outcome = intent.Yields<string>(TestData.ResultValue);

        _ = auditor
            .Capture(intent, source.Token)
            .Returns(Task.FromResult(TestData.Identity));

        _ = next
            .Handle(intent, source.Token)
            .Returns(Task.FromResult(outcome));

        var subject = new AuditHandler<TestData.TestMutation, string>(auditor, new AuditOptions(), Substitute.For<IScopeManager>(), next);

        // Act
        Outcome<string> result = await subject.Handle(intent, source.Token);

        // Assert
        _ = await Assert.That(result).IsSameReferenceAs(outcome);
        await auditor.Received(1).Complete(TestData.Identity, outcome, source.Token);
        await auditor.DidNotReceive().Fail(Arg.Any<Exception>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GivenCaptureThrowsThenFailureIsNotAudited()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var exception = new InvalidOperationException();
        IAuditor auditor = Substitute.For<IAuditor>();
        IHandler<TestData.TestMutation, string> next = Substitute.For<IHandler<TestData.TestMutation, string>>();
        var intent = new Intent<TestData.TestMutation>(TestData.CreateLedger(), TestData.PreparedAt, new TestData.TestMutation());

        _ = auditor
            .Capture(intent, source.Token)
            .Returns(Task.FromException<Guid>(exception));

        var subject = new AuditHandler<TestData.TestMutation, string>(auditor, new AuditOptions(), Substitute.For<IScopeManager>(), next);

        // Act
        Exception? result = await Capture(() => subject.Handle(intent, source.Token));

        // Assert
        _ = await Assert.That(result).IsSameReferenceAs(exception);
        _ = await next.DidNotReceive().Handle(Arg.Any<Intent<TestData.TestMutation>>(), Arg.Any<CancellationToken>());
        await auditor.DidNotReceive().Fail(Arg.Any<Exception>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GivenNextHandlerThrowsThenFailureIsAudited()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var exception = new InvalidOperationException();
        IAuditor auditor = Substitute.For<IAuditor>();
        IHandler<TestData.TestMutation, string> next = Substitute.For<IHandler<TestData.TestMutation, string>>();
        var intent = new Intent<TestData.TestMutation>(TestData.CreateLedger(), TestData.PreparedAt, new TestData.TestMutation());

        _ = auditor
            .Capture(intent, source.Token)
            .Returns(Task.FromResult(TestData.Identity));

        _ = next
            .Handle(intent, source.Token)
            .Returns(Task.FromException<Outcome<string>>(exception));

        var subject = new AuditHandler<TestData.TestMutation, string>(auditor, new AuditOptions(), Substitute.For<IScopeManager>(), next);

        // Act
        Exception? result = await Capture(() => subject.Handle(intent, source.Token));

        // Assert
        _ = await Assert.That(result).IsSameReferenceAs(exception);
        await auditor.Received(1).Fail(exception, TestData.Identity, source.Token);
    }

    [Test]
    public async Task GivenCompleteThrowsThenFailureIsAudited()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var exception = new InvalidOperationException();
        IAuditor auditor = Substitute.For<IAuditor>();
        IHandler<TestData.TestMutation, string> next = Substitute.For<IHandler<TestData.TestMutation, string>>();
        var intent = new Intent<TestData.TestMutation>(TestData.CreateLedger(), TestData.PreparedAt, new TestData.TestMutation());
        Outcome<string> outcome = intent.Yields<string>(TestData.ResultValue);

        _ = auditor
            .Capture(intent, source.Token)
            .Returns(Task.FromResult(TestData.Identity));

        _ = next
            .Handle(intent, source.Token)
            .Returns(Task.FromResult(outcome));

        _ = auditor
            .Complete(TestData.Identity, outcome, source.Token)
            .Returns(Task.FromException(exception));

        var subject = new AuditHandler<TestData.TestMutation, string>(auditor, new AuditOptions(), Substitute.For<IScopeManager>(), next);

        // Act
        Exception? result = await Capture(() => subject.Handle(intent, source.Token));

        // Assert
        _ = await Assert.That(result).IsSameReferenceAs(exception);
        await auditor.Received(1).Fail(exception, TestData.Identity, source.Token);
    }

    private static async Task<Exception?> Capture(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            return exception;
        }

        return default;
    }
}