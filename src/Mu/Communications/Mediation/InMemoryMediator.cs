namespace Mu.Communications.Mediation;

using System.Threading;
using System.Threading.Tasks;
using Light.GuardClauses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mu.Communications.Messaging;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;
using static Mu.Communications.Mediation.InMemoryMediator_Resources;

/// <summary>
/// Resolves and executes handlers for use cases through dependency injection.
/// </summary>
/// <param name="logger">The logger that records handler execution and failures.</param>
/// <param name="provider">The service provider used to resolve handlers.</param>
public sealed partial class InMemoryMediator(ILogger<InMemoryMediator> logger, IServiceProvider provider)
    : IMediator
{
    private readonly ILogger<InMemoryMediator> _logger = logger.MustNotBeNull(message: ConstructorLoggerRequired);
    private readonly IServiceProvider _provider = provider.MustNotBeNull(message: ConstructorProviderRequired);

    /// <inheritdoc/>
    public async Task<Result<TResult>> Execute<TUseCase, TResult>(TUseCase useCase, CancellationToken cancellationToken)
        where TUseCase : UseCase
        where TResult : notnull
    {
        _ = useCase.MustNotBeNull(message: ExecuteUseCaseRequired);

        cancellationToken.ThrowIfCancellationRequested();

        using var scope = new Scope(useCase);

        Type useCaseType = typeof(TUseCase);

        LogExecutionRequested(_logger, useCaseType, useCase.Identity);

        try
        {
            IHandler<TUseCase, TResult> handler = _provider.GetRequiredService<IHandler<TUseCase, TResult>>();

            var intent = new Intent<TUseCase>(scope.Ledger, useCase);

            Outcome<TResult> outcome = await handler
                .Handle(intent, cancellationToken)
                .ConfigureAwait(false);

            LogExecutionSucceeded(_logger, useCaseType, useCase.Identity);

            return outcome;
        }
        catch (Exception exception)
        {
            LogExecutionFailed(_logger, useCaseType, useCase.Identity, exception);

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