namespace Mu.Auditing;

using System;
using Light.GuardClauses;
using Mu.Auditing.Configuration;
using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using static Mu.Auditing.AuditHandler_Resources;

/// <summary>
/// Records the intent and outcome of each operation selected by the audit policy.
/// </summary>
/// <typeparam name="TUseCase">The use case handled by the pipeline.</typeparam>
/// <typeparam name="TResult">The value returned by the use case.</typeparam>
/// <param name="auditor">The destination for captured intents, outcomes and errors.</param>
/// <param name="options">The audit scopes for mutational and non-mutational operations.</param>
/// <param name="manager">The source of the current operation scope.</param>
/// <param name="next">The handler to invoke after deciding whether to audit the intent.</param>
public sealed class AuditHandler<TUseCase, TResult>(IAuditor auditor, AuditOptions options, IScopeManager manager, IHandler<TUseCase, TResult> next)
    : IHandler<TUseCase, TResult>
    where TUseCase : UseCase
    where TResult : notnull
{
    private readonly IAuditor _auditor = auditor.MustNotBeNull(message: ConstructorAuditorRequired);
    private readonly AuditOptions _options = options.MustNotBeNull(message: ConstructorOptionsRequired);
    private readonly IScopeManager _manager = manager.MustNotBeNull(message: ConstructorManagerRequired);
    private readonly IHandler<TUseCase, TResult> _next = next.MustNotBeNull(message: ConstructorNextRequired);

    /// <inheritdoc />
    public async Task<Outcome<TResult>> Handle(Intent<TUseCase> intent, CancellationToken cancellationToken)
    {
        _ = intent.MustNotBeNull(message: HandleIntentRequired);

        cancellationToken.ThrowIfCancellationRequested();

        if (ShouldAudit(intent))
        {
            return await HandleWithAuditing(intent, cancellationToken);
        }

        return await _next
            .Handle(intent, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<Outcome<TResult>> HandleWithAuditing(Intent<TUseCase> intent, CancellationToken cancellationToken)
    {
        Guid identity = Guid.Empty;

        try
        {
            identity = await _auditor
                .Capture(intent, cancellationToken)
                .ConfigureAwait(false);

            Outcome<TResult> result = await _next
                .Handle(intent, cancellationToken)
                .ConfigureAwait(false);

            await _auditor.Complete(identity, result, cancellationToken)
                .ConfigureAwait(false);

            return result;
        }
        catch (Exception exception)
        {
            if (identity != Guid.Empty)
            {
                await _auditor
                    .Fail(exception, identity, cancellationToken)
                    .ConfigureAwait(false);
            }

            throw;
        }
    }

    private bool ShouldAudit(TUseCase useCase)
    {
        AuditOperationScope operation = useCase is Mutational
            ? _options.Mutational
            : _options.NonMutational;

        return _manager.Scope == Scope.External || operation == AuditOperationScope.All;
    }
}