namespace Mu.Persistence;

using System.Security.Claims;
using System.Text.Json;
using Light.GuardClauses;
using Microsoft.AspNetCore.Http;
using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence.Configuration;
using static Mu.Persistence.IdempotencyHandler_Resources;

/// <summary>
/// Coordinates a hosted mutation with the transaction provider of its aggregate.
/// </summary>
internal sealed class IdempotencyHandler<TAggregate, TIdentity, TUseCase, TResult>(
    IWriteStore<TAggregate, TIdentity> store,
    IdempotencyOptions options,
    IHttpContextAccessor accessor,
    IHandler<TUseCase, TResult> next)
    : IHandler<TUseCase, TResult>
    where TAggregate : Aggregate
    where TIdentity : struct
    where TUseCase : Mutational
    where TResult : notnull
{
    private readonly IWriteStore<TAggregate, TIdentity> _store = store.MustNotBeNull(message: ConstructorStoreRequired);
    private readonly IdempotencyOptions _options = options.MustNotBeNull(message: ConstructorOptionsRequired);
    private readonly IHttpContextAccessor _accessor = accessor.MustNotBeNull(message: ConstructorAccessorRequired);
    private readonly IHandler<TUseCase, TResult> _next = next.MustNotBeNull(message: ConstructorNextRequired);

    /// <inheritdoc />
    public async Task<Outcome<TResult>> Handle(Intent<TUseCase> intent, CancellationToken cancellationToken)
    {
        _ = intent.MustNotBeNull(message: HandleIntentRequired);

        cancellationToken.ThrowIfCancellationRequested();

        if (_store.Idempotency is not { } transactions)
        {
            // A custom store must supply its own transaction boundary. Never simulate durability with a separate cache.
            return await _next.Handle(intent, cancellationToken).ConfigureAwait(false);
        }

        TUseCase useCase = intent.UseCase;
        string scope = _options.ResolveScope is { } resolve
            ? await resolve(useCase, cancellationToken).ConfigureAwait(false)
            : GetScope(_accessor.HttpContext?.User);

        string operation = _options.Operation is { } name ? name(useCase) : typeof(TUseCase).FullName!;
        var request = new IdempotencyRequest(useCase.Identity, operation, scope, RequestFingerprint.Create(useCase), _options.Retention);

        Outcome<TResult>? original = default;
        Result<TResult> result = await transactions.Execute(request, Execute, cancellationToken).ConfigureAwait(false);

        // Preserve the first handler's outcome. A retry gets the current attempt's trace.
        return original ?? intent.Yields(result);

        async Task<Result<TResult>> Execute(CancellationToken token)
        {
            original = await _next.Handle(intent, token).ConfigureAwait(false);

            return original.Result;
        }
    }

    private static string GetScope(ClaimsPrincipal? user)
    {
        ClaimsIdentity[] authenticated = user is null ? [] : [.. user.Identities.Where(candidate => candidate.IsAuthenticated)];

        if (authenticated.Length == 0)
        {
            return string.Empty;
        }

        if (authenticated.Length != 1)
        {
            throw new InvalidOperationException(ScopeSubjectRequired);
        }

        ClaimsIdentity identity = authenticated[0];
        Claim? subject = identity.FindFirst(ClaimTypes.NameIdentifier) ?? identity.FindFirst("sub");

        if (string.IsNullOrWhiteSpace(subject?.Value))
        {
            throw new InvalidOperationException(ScopeSubjectRequired);
        }

        string? tenant = identity.FindFirst("tid")?.Value
            ?? identity.FindFirst("tenant_id")?.Value
            ?? identity.FindFirst("http://schemas.microsoft.com/identity/claims/tenantid")?.Value;

        return JsonSerializer.Serialize(new[] { identity.AuthenticationType, subject.Issuer, tenant, subject.Value });
    }
}