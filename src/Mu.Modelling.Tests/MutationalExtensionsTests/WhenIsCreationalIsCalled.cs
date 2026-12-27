namespace Mu.Modelling.MutationalExtensionsTests;

public sealed class WhenIsCreationalIsCalled
{
    [Test]
    public async Task GivenNullMutationalThenIdentifiesTheArgument()
    {
        // Arrange
        Mutational mutational = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => mutational.IsCreational());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(mutational));
    }

    [Test]
    public async Task GivenMutationalThenReturnsUpdatedInstance()
    {
        // Arrange
        Mutational original = ModellingTestData.CreateMutational();

        // Act
        Mutational result = original.IsCreational();

        // Assert
        _ = await Assert.That(result).IsNotSameReferenceAs(original);
        _ = await Assert.That(result.Type).IsEqualTo(Mutational.Kinds.Creational);
        _ = await Assert.That(result.Fact).IsEqualTo(original.Fact);
    }
}