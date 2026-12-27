namespace Mu.RangeTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("from")]
    [Arguments("to")]
    public async Task GivenMissingBoundThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        string from = missing == nameof(from) ? default! : "a";
        string to = missing == nameof(to) ? default! : "z";
        string expected = missing == nameof(from) ? Range_Resources.ConstructorFromRequired : Range_Resources.ConstructorToRequired;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new Range<string>(from, to));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }

    [Test]
    public async Task GivenAscendingBoundsThenPropertiesAreAssigned()
    {
        // Arrange
        const int from = 1;
        const int to = 3;

        // Act
        var result = new Range<int>(from, to);

        // Assert
        _ = await Assert.That(result.From).IsEqualTo(from);
        _ = await Assert.That(result.To).IsEqualTo(to);
    }

    [Test]
    public async Task GivenEqualBoundsThenPropertiesAreAssigned()
    {
        // Arrange
        const int bound = 3;

        // Act
        var result = new Range<int>(bound, bound);

        // Assert
        _ = await Assert.That(result.From).IsEqualTo(bound);
        _ = await Assert.That(result.To).IsEqualTo(bound);
    }

    [Test]
    public async Task GivenDescendingBoundsThenThrowsArgumentException()
    {
        // Arrange
        const int from = 3;
        const int to = 1;
        const string expectedMessage = "The From value `3` must be less than or equal to the To value `1`.";

        // Act
        Exception? exception = Capture(() => _ = new Range<int>(from, to));

        // Assert
        _ = await Assert.That(exception).IsTypeOf<ArgumentException>();
        _ = await Assert.That(((ArgumentException)exception!).ParamName).IsEqualTo(nameof(to));
        _ = await Assert.That(exception.Message.StartsWith(expectedMessage, StringComparison.Ordinal)).IsTrue();
    }

    private static Exception? Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            return exception;
        }

        return default;
    }
}