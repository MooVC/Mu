namespace Mu;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Light.GuardClauses;
using ProtoBuf;
using static Mu.Result_Resources;

/// <summary>
/// Represents the outcome of an operation that can either succeed with a value or fail with validation errors.
/// </summary>
/// <typeparam name="T">The type of value produced when the operation succeeds.</typeparam>
[ProtoContract(Surrogate = typeof(Result.Contract<>))]
public sealed partial record Result<T>
    where T : notnull
{
    private Result(T value)
        : this([], true, value)
    {
    }

    [JsonConstructor]
    private Result(ImmutableArray<ValidationResult> failures, bool isSuccessful, T? value)
    {
        Failures = failures;
        IsSuccessful = isSuccessful;
        Value = value;
    }

    /// <summary>
    /// Gets a value indicating whether the result is successful.
    /// </summary>
    /// <value><see langword="true"/> when the result carries a value. Otherwise, the result carries validation failures.</value>
    [MemberNotNullWhen(true, nameof(Value))]
    public bool IsSuccessful { get; }

    /// <summary>
    /// Gets the validation failures associated with an unsuccessful result.
    /// </summary>
    /// <value>The validation errors returned by the operation.</value>
    /// <exception cref="InvalidOperationException">The operation succeeded.</exception>
    public ImmutableArray<ValidationResult> Failures => IsSuccessful
        ? throw new InvalidOperationException(FailuresIsSuccessfulFalseRequired)
        : field;

    /// <summary>
    /// Gets the successful value.
    /// </summary>
    /// <value>The value produced by the operation.</value>
    /// <exception cref="InvalidOperationException">The operation failed validation.</exception>
    public T? Value => IsSuccessful
        ? field
        : throw new InvalidOperationException(ValueIsSuccessfulTrueRequired);

    /// <summary>
    /// Converts a successful value to a <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="value">The successful value.</param>
    public static implicit operator Result<T>(T value)
    {
        return new(value.MustNotBeNullReference(message: ImplicitValueRequired));
    }

    /// <summary>
    /// Converts a single validation failure to an unsuccessful <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="failure">The validation failure.</param>
    public static implicit operator Result<T>(ValidationResult failure)
    {
        return new([failure.MustNotBeNull(message: ImplicitFailureRequired)], false, default);
    }

    /// <summary>
    /// Converts multiple validation failures to an unsuccessful <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="failures">The validation failures.</param>
    public static implicit operator Result<T>(ImmutableArray<ValidationResult> failures)
    {
        Check.InvalidArgument(failures.IsDefaultOrEmpty, nameof(failures), FailuresRequired);

        foreach (ValidationResult failure in failures)
        {
            _ = failure.MustNotBeNull(message: ImplicitFailureItemRequired);
        }

        return new(failures, false, default);
    }

    /// <summary>
    /// Executes callbacks depending on whether the result is successful.
    /// </summary>
    /// <param name="failure">The optional callback that receives the validation failures.</param>
    /// <param name="success">The optional callback that receives the successful value.</param>
    /// <returns>The original result after the selected callback completes.</returns>
    public Result<T> When(Action<ImmutableArray<ValidationResult>>? failure = default, Action<T>? success = default)
    {
        failure ??= _ => { };
        success ??= _ => { };

        if (IsSuccessful)
        {
            success(Value);
        }
        else
        {
            failure(Failures);
        }

        return this;
    }

    /// <summary>
    /// Executes asynchronous callbacks depending on whether the result is successful.
    /// </summary>
    /// <param name="failure">The optional callback that receives the validation failures.</param>
    /// <param name="success">The optional callback that receives the successful value.</param>
    /// <returns>The original result after the selected callback completes.</returns>
    public async Task<Result<T>> When(Func<ImmutableArray<ValidationResult>, Task>? failure = default, Func<T, Task>? success = default)
    {
        failure ??= _ => Task.CompletedTask;
        success ??= _ => Task.CompletedTask;

        Task action = IsSuccessful
            ? success(Value)
            : failure(Failures);

        await action.ConfigureAwait(false);

        return this;
    }

    /// <summary>
    /// Projects a successful value to a <see langword="new"/> result type.
    /// </summary>
    /// <typeparam name="TResult">The type produced by the projection.</typeparam>
    /// <param name="success">The projection to apply to the successful value.</param>
    /// <returns>The projected success or the original validation failures.</returns>
    public Result<TResult> Select<TResult>(Func<T, TResult> success)
        where TResult : notnull
    {
        _ = success.MustNotBeNull(message: SelectSuccessRequired);

        if (IsSuccessful)
        {
            return success(Value);
        }

        return Failures;
    }

    /// <summary>
    /// Projects a successful value to a <see langword="new"/> result type asynchronously.
    /// </summary>
    /// <typeparam name="TResult">The type produced by the projection.</typeparam>
    /// <param name="success">The projection to apply to the successful value.</param>
    /// <returns>The projected success or the original validation failures.</returns>
    public async Task<Result<TResult>> Select<TResult>(Func<T, Task<TResult>> success)
        where TResult : notnull
    {
        _ = success.MustNotBeNull(message: SelectSuccessRequired);

        if (IsSuccessful)
        {
            return await success(Value)
                .ConfigureAwait(false);
        }

        return Failures;
    }

    /// <summary>
    /// Projects the result to a value by handling both success and failure paths.
    /// </summary>
    /// <typeparam name="TResult">The common return type of both projections.</typeparam>
    /// <param name="failure">The projection to apply to the validation failures.</param>
    /// <param name="success">The projection to apply to the successful value.</param>
    /// <returns>The value produced by the applicable projection.</returns>
    public TResult Select<TResult>(Func<ImmutableArray<ValidationResult>, TResult> failure, Func<T, TResult> success)
    {
        _ = success.MustNotBeNull(message: SelectSuccessRequired);
        _ = failure.MustNotBeNull(message: SelectFailureRequired);

        return IsSuccessful
            ? success(Value)
            : failure(Failures);
    }

    /// <summary>
    /// Projects the result to a value asynchronously by handling both success and failure paths.
    /// </summary>
    /// <typeparam name="TResult">The common return type of both projections.</typeparam>
    /// <param name="failure">The projection to apply to the validation failures.</param>
    /// <param name="success">The projection to apply to the successful value.</param>
    /// <returns>The value produced by the applicable projection.</returns>
    public Task<TResult> Select<TResult>(Func<ImmutableArray<ValidationResult>, Task<TResult>> failure, Func<T, Task<TResult>> success)
    {
        _ = success.MustNotBeNull(message: SelectSuccessRequired);
        _ = failure.MustNotBeNull(message: SelectFailureRequired);

        return IsSuccessful
            ? success(Value)
            : failure(Failures);
    }
}