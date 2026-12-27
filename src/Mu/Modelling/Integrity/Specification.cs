namespace Mu.Modelling.Integrity;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using Ardalis.GuardClauses;
using Mu.Modelling.Behavior;
using static Mu.Modelling.Integrity.Specification_Resources;

/// <summary>
/// Base implementation for specifications over non-mutational use cases.
/// </summary>
/// <typeparam name="TIntent">The non-mutational use case type.</typeparam>
public abstract class Specification<TIntent>
    : ISpecification<TIntent>
    where TIntent : NonMutational
{
    /// <inheritdoc/>
    public IAsyncEnumerable<ValidationResult> Enforce(TIntent intent, CancellationToken cancellationToken)
    {
        _ = Guard.Against.Null(intent, message: EnforceIntentRequired);

        return PerformEnforce(intent, cancellationToken);
    }

    /// <summary>
    /// Checks the use case after the intent has been validated.
    /// </summary>
    /// <param name="intent">The use case to validate.</param>
    /// <param name="cancellationToken">The token used to cancel validation.</param>
    /// <returns>A sequence of validation failures, empty when the use case satisfies the specification.</returns>
    protected abstract IAsyncEnumerable<ValidationResult> PerformEnforce(TIntent intent, CancellationToken cancellationToken);
}