namespace Mu.Modelling.MutationalExtensionsTests;

public sealed class WhenIsTransitionalIsCalled
{
    [Test]
    public async Task GivenNullMutationalThenIdentifiesTheArgument()
    {
        // Arrange
        Mutational mutational = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => mutational.IsTransitional());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(mutational));
    }

    [Test]
    public async Task GivenMutationalThenReturnsUpdatedInstance()
    {
        // Arrange
        Mutational original = ModellingTestData.CreateMutational();

        // Act
        Mutational result = original.IsTransitional();

        // Assert
        _ = await Assert.That(result).IsNotSameReferenceAs(original);
        _ = await Assert.That(result.Type).IsEqualTo(Mutational.Kinds.Transitional);
        _ = await Assert.That(result.Fact).IsEqualTo(original.Fact);
    }
}