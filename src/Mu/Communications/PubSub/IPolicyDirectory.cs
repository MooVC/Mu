namespace Mu.Communications.PubSub;

using Mu.Communications.Messaging;

/// <summary>
/// Locates policies for published events.
/// </summary>
public interface IPolicyDirectory
{
    /// <summary>
    /// Resolves a policy for the supplied event in the current service scope.
    /// </summary>
    /// <param name="event">The event to match.</param>
    /// <param name="provider">The service provider for the current scope.</param>
    /// <returns>The resolved policy, or <see langword="null"/> if no policy can be resolved.</returns>
    IPolicy? Find(Event @event, IServiceProvider provider);
}