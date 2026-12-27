namespace Mu.Communications.Mediation;

using Light.GuardClauses;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.Services;
using static Mu.Communications.Mediation.ServiceHandler_Resources;

/// <summary>
/// Adapts an <see cref="IService{TUseCase, TResult}"/> to the mediation handler contract.
/// </summary>
/// <typeparam name="TUseCase">The type of use case to execute.</typeparam>
/// <typeparam name="TResult">The type of the successful result.</typeparam>
/// <param name="service">The service that executes the use case.</param>
public sealed class ServiceHandler<TUseCase, TResult>(IService<TUseCase, TResult> service)
    : IHandler<TUseCase, TResult>
    where TUseCase : UseCase
    where TResult : notnull
{
    private readonly IService<TUseCase, TResult> _service = service.MustNotBeNull(message: ConstructorServiceRequired);

    /// <inheritdoc/>
    public async Task<Outcome<TResult>> Handle(Intent<TUseCase> intent, CancellationToken cancellationToken)
    {
        _ = intent.MustNotBeNull(message: HandleIntentRequired);

        cancellationToken.ThrowIfCancellationRequested();

        Result<TResult> result = await _service
            .Execute(intent.UseCase, cancellationToken)
            .ConfigureAwait(false);

        return intent.Yields(result);
    }
}