namespace Mu.Configuration;

using System.ComponentModel;
using System.Globalization;

/// <summary>
/// Converts configuration strings into named selections using their string constructor.
/// </summary>
/// <typeparam name="TValue">The selection type to construct.</typeparam>
internal sealed class StringValueTypeConverter<TValue> : TypeConverter
{
    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    /// <inheritdoc />
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        return value is string text
            ? Activator.CreateInstance(typeof(TValue), text)
            : base.ConvertFrom(context, culture, value);
    }
}