namespace Mu.Communications.Mediation;

using Mu.Modelling.Behavior;

/// <summary>
/// Dispatches use cases to their registered handlers.
/// </summary>
public interface IMediator
{
    /// <summary>
    /// Executes a use case through its handler.
    /// </summary>
    /// <typeparam name="TUseCase">The type of use case to execute.</typeparam>
    /// <typeparam name="TResult">The type of the successful result.</typeparam>
    /// <param name="useCase">The use case to execute.</param>
    /// <param name="cancellationToken">The token used to cancel execution.</param>
    /// <returns>The successful value or the validation failures returned by the use case.</returns>
    Task<Result<TResult>> Execute<TUseCase, TResult>(TUseCase useCase, CancellationToken cancellationToken)
        where TUseCase : UseCase
        where TResult : notnull;
}