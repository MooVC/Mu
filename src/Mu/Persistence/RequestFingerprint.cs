namespace Mu.Persistence;

using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;
using Mu.Modelling.Behavior;

/// <summary>
/// Hashes the request's JSON data in deterministic property order, independent of dictionary insertion order.
/// </summary>
internal static class RequestFingerprint
{
    private static readonly JsonSerializerOptions _options = new() { IncludeFields = true };

    /// <summary>Computes a fingerprint of the mutation payload without the request identity or model metadata.</summary>
    /// <param name="useCase">The mutation whose payload is compared across attempts.</param>
    /// <returns>The hexadecimal SHA-256 digest of the payload with its JSON properties in ordinal order.</returns>
    internal static string Create(Mutational useCase)
    {
        JsonElement element = JsonSerializer.SerializeToElement(useCase, useCase.GetType(), _options);
        var buffer = new ArrayBufferWriter<byte>();

        using (var writer = new Utf8JsonWriter(buffer))
        {
            Write(writer, element, request: true);
        }

        return Convert.ToHexString(SHA256.HashData(buffer.WrittenSpan));
    }

    private static void Write(Utf8JsonWriter writer, JsonElement element, bool request = false)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();

                foreach (JsonProperty property in element.EnumerateObject().OrderBy(item => item.Name, StringComparer.Ordinal))
                {
                    if (request && property.Name is nameof(Causal.Model) or nameof(Causal.Identity))
                    {
                        continue;
                    }

                    writer.WritePropertyName(property.Name);
                    Write(writer, property.Value);
                }

                writer.WriteEndObject();

                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();

                foreach (JsonElement item in element.EnumerateArray())
                {
                    Write(writer, item);
                }

                writer.WriteEndArray();

                break;
            default:
                element.WriteTo(writer);

                break;
        }
    }
}