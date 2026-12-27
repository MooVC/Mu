namespace Mu.Modelling.Services.TransformTests;

using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullTransformsThenIdentifiesTheArgument()
    {
        // Arrange
        IEnumerable<ITransform<TestData.TestAggregate, TestData.TestFact>> transforms = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new Transform<TestData.TestAggregate, TestData.TestFact>(transforms));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(transforms));
    }
}