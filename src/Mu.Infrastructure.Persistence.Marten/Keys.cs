namespace Mu.Infrastructure.Persistence.Marten;

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Light.GuardClauses;
using static Mu.Infrastructure.Persistence.Marten.Keys_Resources;

/// <summary>
/// Encodes aggregate identities as Marten stream keys independently of the fact payload serializer.
/// </summary>
/// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
/// <param name="category">The category shared by streams for one aggregate type.</param>
/// <param name="converter">An optional JSON converter for aggregate identities.</param>
internal sealed class Keys<TIdentity>(string category, JsonConverter<TIdentity>? converter)
    where TIdentity : struct
{
    private readonly JsonSerializerOptions _options = converter is null
        ? JsonSerializerOptions.Default
        : new JsonSerializerOptions { Converters = { converter } };

    /// <summary>
    /// Gets the prefix used to find all streams in the category.
    /// </summary>
    /// <value>The encoded category and delimiters shared by all identities in this stream category.</value>
    public string Prefix { get; } = CreatePrefix(category);

    /// <summary>
    /// Reads the aggregate identity after the category prefix.
    /// </summary>
    /// <param name="key">A stream key from this category.</param>
    /// <returns>The aggregate identity encoded in the key.</returns>
    public TIdentity Decode(string key)
    {
        _ = key.MustStartWith(Prefix, StringComparison.Ordinal, message: DecodeKeyInvalid);

        return JsonSerializer.Deserialize<TIdentity>(key.AsSpan(Prefix.Length), _options);
    }

    /// <summary>
    /// Creates a stream key and verifies that it decodes to the original identity.
    /// </summary>
    /// <param name="identity">The aggregate identity to encode.</param>
    /// <returns>The category prefix followed by the serialized identity.</returns>
    /// <exception cref="ArgumentException">The identity is the default value or changes when decoded.</exception>
    public string Encode(TIdentity identity)
    {
        _ = identity.MustNotBeDefault(message: EncodeIdentityInvalid);

        string encoded = identity switch
        {
            decimal number when converter is null => number.ToString("G29", CultureInfo.InvariantCulture),
            DateTimeOffset instant when converter is null => JsonSerializer.Serialize(instant.ToUniversalTime()),
            DateTime date when converter is null => JsonSerializer.Serialize(DateTime.SpecifyKind(date, DateTimeKind.Unspecified)),
            _ => JsonSerializer.Serialize(identity, _options),
        };

        string key = string.Concat(Prefix, encoded);

        if (!EqualityComparer<TIdentity>.Default.Equals(identity, Decode(key)))
        {
            throw new ArgumentException(EncodeIdentityInvalid, nameof(identity));
        }

        return key;
    }

    private static string CreatePrefix(string category)
    {
        _ = category.MustNotBeNullOrWhiteSpace(message: ConstructorCategoryRequired);

        return string.Concat("mu:", Convert.ToBase64String(Encoding.UTF8.GetBytes(category)), ":");
    }
}