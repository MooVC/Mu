namespace Mu.Modelling.Services.ReflectionTransformTests;

using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullProviderThenIdentifiesTheArgument()
    {
        // Arrange
        IServiceProvider provider = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new ReflectionTransform<TestData.TestAggregate>(provider));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(provider));
    }
}