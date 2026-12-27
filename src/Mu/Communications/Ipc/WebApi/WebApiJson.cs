namespace Mu.Communications.Ipc.WebApi;

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Mu.Modelling.Behavior;

/// <summary>
/// Configures JSON serialization for Mu Web API clients and servers.
/// </summary>
internal static class WebApiJson
{
    /// <summary>
    /// Gets the shared JSON settings for Web API messages.
    /// </summary>
    /// <value>Web defaults that preserve causal metadata and omit the runtime model.</value>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(ConfigureCausal);

        return new(JsonSerializerDefaults.Web) { TypeInfoResolver = resolver };
    }

    private static void ConfigureCausal(JsonTypeInfo information)
    {
        if (!typeof(Causal).IsAssignableFrom(information.Type))
        {
            return;
        }

        foreach (JsonPropertyInfo property in information.Properties.ToArray())
        {
            if (property.AttributeProvider is not PropertyInfo member)
            {
                continue;
            }

            if (member.Name == nameof(Causal.Model))
            {
                _ = information.Properties.Remove(property);
            }
            else if (member.Name is nameof(Causal.Identity) or nameof(Causal.Proposed))
            {
                property.Set = member.SetValue;
            }
            else if (IsTransitionTarget(member))
            {
                property.Set = member.SetValue;
            }
        }
    }

    private static bool IsTransitionTarget(PropertyInfo member)
    {
        return member.DeclaringType is { IsGenericType: true } declaring
            && declaring.GetGenericTypeDefinition() == typeof(Transitional<,>);
    }
}