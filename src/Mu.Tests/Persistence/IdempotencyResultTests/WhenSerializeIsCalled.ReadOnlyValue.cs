namespace Mu.Persistence.IdempotencyResultTests;

public sealed partial class WhenSerializeIsCalled
{
    private sealed class ReadOnlyValue(int value)
    {
        public ReadOnlyValue()
            : this(default)
        {
        }

        public int Value { get; } = value;
    }
}