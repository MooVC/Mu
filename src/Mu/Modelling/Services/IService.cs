namespace Mu.Modelling.Services;

/// <summary>
/// Executes a use case and reports its result.
/// </summary>
/// <typeparam name="TUseCase">The type of use case to execute.</typeparam>
/// <typeparam name="TResult">The type of the successful result.</typeparam>
public interface IService<in TUseCase, TResult>
    where TResult : notnull
{
    /// <summary>
    /// Executes the supplied use case.
    /// </summary>
    /// <param name="useCase">The request to execute.</param>
    /// <param name="cancellationToken">The token used to cancel execution.</param>
    /// <returns>The successful value or the validation failures.</returns>
    Task<Result<TResult>> Execute(TUseCase useCase, CancellationToken cancellationToken);
}