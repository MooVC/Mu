namespace Mu.Persistence;

public sealed partial class InMemoryStream<TIdentity>
{
    private sealed class Execution
    {
        internal TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Dictionary<string, Receipt?>? Requests { get; init; }

        internal Transaction? Transaction { get; set; }
    }
}