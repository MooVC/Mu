namespace Mu.Communications.Mediation.ServiceHandlerTests;

using Mu.Modelling.Services;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullServiceThenIdentifiesTheArgument()
    {
        // Arrange
        IService<TestData.TestMutation, string> service = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new ServiceHandler<TestData.TestMutation, string>(service));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(service));
    }
}