namespace Mu.Persistence;

/// <summary>
/// The stream already exists on creation or no longer has the revision expected by a writer.
/// </summary>
public sealed class StreamConcurrencyException
    : InvalidOperationException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StreamConcurrencyException"/> class.
    /// </summary>
    public StreamConcurrencyException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamConcurrencyException"/> class with a description of the conflict.
    /// </summary>
    /// <param name="message">The stream creation or revision conflict.</param>
    public StreamConcurrencyException(string? message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamConcurrencyException"/> class with the underlying provider error.
    /// </summary>
    /// <param name="message">The stream creation or revision conflict.</param>
    /// <param name="innerException">The exception raised by the persistence provider.</param>
    public StreamConcurrencyException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }
}