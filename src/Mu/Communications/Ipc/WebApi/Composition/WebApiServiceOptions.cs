namespace Mu.Communications.Ipc.WebApi.Composition;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Contains request limits for one hosted Web API service.
/// </summary>
/// <typeparam name="TService">The hosted service.</typeparam>
[SuppressMessage("Major Code Smell", "S2326:Unused type parameters should be removed", Justification = "The service type identifies independent settings registrations for each hosted feature.")]
public sealed record WebApiServiceOptions<TService>
    where TService : class
{
    /// <summary>
    /// Gets the maximum request body size in bytes, or <see langword="null"/> for no limit.
    /// </summary>
    /// <value>The request body limit in bytes, or <see langword="null"/> for unlimited requests.</value>
    public long? MaxRequestBodySize { get; init; }
}