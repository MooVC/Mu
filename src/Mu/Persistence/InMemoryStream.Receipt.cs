namespace Mu.Persistence;

public sealed partial class InMemoryStream<TIdentity>
{
    private sealed record Receipt(string Fingerprint, string Data, TimeSpan? Retention);
}