namespace Mu.Modelling.Behavior;

/// <summary>
/// Defines an implicit conversion from a source value to the implementing type.
/// </summary>
/// <typeparam name="TSelf">The type produced by the conversion.</typeparam>
/// <typeparam name="TSource">The type of value to convert.</typeparam>
public interface IConvertFrom<out TSelf, in TSource>
    where TSelf : IConvertFrom<TSelf, TSource>
{
    /// <summary>
    /// Converts a source value to the implementing type.
    /// </summary>
    /// <param name="subject">The source value.</param>
    /// <returns>The value represented as <typeparamref name="TSelf"/>.</returns>
    static abstract implicit operator TSelf(TSource subject);
}