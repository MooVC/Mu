namespace Mu.Modelling.DescriptionTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullValueThenTheDescriptionIsEmpty()
    {
        // Arrange
        string value = default!;

        // Act
        var description = new Description(value);

        // Assert
        _ = await Assert.That(description.IsUndescribed).IsTrue();
        _ = await Assert.That(description.ToString()).IsEqualTo(string.Empty);
    }
}