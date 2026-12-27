namespace Mu.Communications.Mediation;

using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.Services;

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
    /// <inheritdoc/>
    public async Task<Outcome<TResult>> Handle(Intent<TUseCase> intent, CancellationToken cancellationToken)
    {
        Result<TResult> result = await service
            .Execute(intent.UseCase, cancellationToken)
            .ConfigureAwait(false);

        return intent.Yields(result);
    }
}