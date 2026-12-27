namespace Mu.Communications.Mediation;

using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;

/// <summary>
/// Handles an intent and produces a corresponding outcome.
/// </summary>
/// <typeparam name="TUseCase">The type of use case to execute.</typeparam>
/// <typeparam name="TResult">The type of the successful result.</typeparam>
public interface IHandler<TUseCase, TResult>
    where TUseCase : UseCase
    where TResult : notnull
{
    /// <summary>
    /// Executes the use case carried by the intent.
    /// </summary>
    /// <param name="intent">The use case and its trace ledger.</param>
    /// <param name="cancellationToken">The token used to cancel execution.</param>
    /// <returns>An outcome containing the result and the updated trace ledger.</returns>
    Task<Outcome<TResult>> Handle(Intent<TUseCase> intent, CancellationToken cancellationToken);
}