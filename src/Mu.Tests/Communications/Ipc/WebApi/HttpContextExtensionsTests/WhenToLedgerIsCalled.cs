namespace Mu.Communications.Ipc.WebApi.HttpContextExtensionsTests;

using Microsoft.AspNetCore.Http;
using Mu.Testing;

public sealed class WhenToLedgerIsCalled
{
    [Test]
    [Arguments("context")]
    [Arguments("useCase")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        HttpContext context = missing == nameof(context) ? default! : new DefaultHttpContext();
        TestData.TestMutation useCase = missing == nameof(useCase) ? default! : new();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = context.ToLedger(useCase));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}