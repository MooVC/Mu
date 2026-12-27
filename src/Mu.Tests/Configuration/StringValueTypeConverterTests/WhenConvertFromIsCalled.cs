namespace Mu.Configuration.StringValueTypeConverterTests;

public sealed class WhenConvertFromIsCalled
{
    [Test]
    public async Task GivenNullValueThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new StringValueTypeConverter<ModeType>();
        object value = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = subject.ConvertFrom(default, default, value));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(value));
    }
}