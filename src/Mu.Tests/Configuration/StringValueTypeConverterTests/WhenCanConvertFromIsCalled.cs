namespace Mu.Configuration.StringValueTypeConverterTests;

public sealed class WhenCanConvertFromIsCalled
{
    [Test]
    public async Task GivenNullSourceTypeThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new StringValueTypeConverter<ModeType>();
        Type sourceType = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = subject.CanConvertFrom(default, sourceType));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(sourceType));
    }
}