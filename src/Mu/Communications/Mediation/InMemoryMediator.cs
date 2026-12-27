namespace Mu.Communications.Mediation;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mu.Communications.Messaging;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;

/// <summary>
/// Resolves and executes handlers for use cases through dependency injection.
/// </summary>
/// <param name="logger">The logger that records handler execution and failures.</param>
/// <param name="provider">The service provider used to resolve handlers.</param>
public sealed partial class InMemoryMediator(ILogger<InMemoryMediator> logger, IServiceProvider provider)
    : IMediator
{
    /// <inheritdoc/>
    public async Task<Result<TResult>> Execute<TUseCase, TResult>(TUseCase useCase, CancellationToken cancellationToken)
        where TUseCase : UseCase
        where TResult : notnull
    {
        using var scope = new Scope(useCase);

        Type useCaseType = typeof(TUseCase);

        LogExecutionRequested(logger, useCaseType, useCase.Identity);

        try
        {
            IHandler<TUseCase, TResult> handler = provider.GetRequiredService<IHandler<TUseCase, TResult>>();

            var intent = new Intent<TUseCase>(scope.Ledger, useCase);

            Outcome<TResult> outcome = await handler
                .Handle(intent, cancellationToken)
                .ConfigureAwait(false);

            LogExecutionSucceeded(logger, useCaseType, useCase.Identity);

            return outcome;
        }
        catch (Exception exception)
        {
            LogExecutionFailed(logger, useCaseType, useCase.Identity, exception);

            throw;
        }
    }

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "Failed to execute `{UseCaseType}`: `{UseCaseId}`")]
    private static partial void LogExecutionFailed(ILogger logger, Type useCaseType, Guid useCaseId, Exception exception);

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Executing `{UseCaseType}`: `{UseCaseId}`")]
    private static partial void LogExecutionRequested(ILogger logger, Type useCaseType, Guid useCaseId);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Successfully executed `{UseCaseType}`: `{UseCaseId}`")]
    private static partial void LogExecutionSucceeded(ILogger logger, Type useCaseType, Guid useCaseId);
}