namespace Mu.Communications.Tracing;

/// <content>Links each trace scope to its enclosing scope.</content>
public partial class Scribe
{
    private sealed record State(Guid? Identity, Ledger Ledger, State? Previous);
}