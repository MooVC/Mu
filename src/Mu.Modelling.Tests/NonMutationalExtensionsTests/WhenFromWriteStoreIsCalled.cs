namespace Mu.Modelling.NonMutationalExtensionsTests;

public sealed class WhenFromWriteStoreIsCalled
{
    [Test]
    public async Task GivenNullNonMutationalThenIdentifiesTheArgument()
    {
        // Arrange
        NonMutational nonMutational = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => nonMutational.FromWriteStore());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(nonMutational));
        _ = await Assert.That(error.Message).StartsWith(MutationalExtensions_Resources.FromWriteStoreNonMutationalRequired);
    }

    [Test]
    public async Task GivenNonMutationalThenReturnsUpdatedInstance()
    {
        // Arrange
        NonMutational original = ModellingTestData.CreateNonMutational();

        // Act
        NonMutational result = original.FromWriteStore();

        // Assert
        _ = await Assert.That(result).IsNotSameReferenceAs(original);
        _ = await Assert.That(result.Source).IsEqualTo(NonMutational.Kinds.WriteStore);
        _ = await Assert.That(result.View).IsEqualTo(original.View);
    }
}