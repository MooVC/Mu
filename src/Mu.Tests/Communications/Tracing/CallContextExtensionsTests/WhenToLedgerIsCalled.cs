namespace Mu.Communications.Tracing.CallContextExtensionsTests;

using Mu.Testing;
using ProtoBuf.Grpc;

public sealed class WhenToLedgerIsCalled
{
    [Test]
    public async Task GivenNullUseCaseThenIdentifiesTheArgument()
    {
        // Arrange
        CallContext context = default;
        TestData.TestMutation useCase = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = context.ToLedger(useCase));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(useCase));
    }
}