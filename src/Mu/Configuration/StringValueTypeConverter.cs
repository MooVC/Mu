namespace Mu.Configuration;

using System.ComponentModel;
using System.Globalization;

internal sealed class StringValueTypeConverter<TValue> : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        return value is string text
            ? Activator.CreateInstance(typeof(TValue), text)
            : base.ConvertFrom(context, culture, value);
    }
}