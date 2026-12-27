namespace Mu.Serialization.DateTimeOffsetSurrogateTests;

public sealed class WhenConstructorIsCalled
{
    private const int MaximumOffsetMinutes = 14 * 60;

    [Test]
    [Arguments(-MaximumOffsetMinutes - 1)]
    [Arguments(MaximumOffsetMinutes + 1)]
    public async Task GivenOutOfRangeOffsetThenIdentifiesTheArgument(int offsetMinutes)
    {
        // Arrange
        long ticks = DateTime.UnixEpoch.Ticks;

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new DateTimeOffsetSurrogate(ticks, offsetMinutes));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(offsetMinutes));
        _ = await Assert.That(error.Message).StartsWith(DateTimeOffsetSurrogate_Resources.ConstructorOffsetMinutesInvalid);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GivenOutOfRangeTicksThenIdentifiesTheArgument(bool belowMinimum)
    {
        // Arrange
        long ticks = belowMinimum ? DateTime.MinValue.Ticks - 1 : DateTime.MaxValue.Ticks + 1;

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new DateTimeOffsetSurrogate(ticks, 0));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(ticks));
        _ = await Assert.That(error.Message).StartsWith(DateTimeOffsetSurrogate_Resources.ConstructorTicksInvalid);
    }

    [Test]
    [Arguments(-MaximumOffsetMinutes)]
    [Arguments(MaximumOffsetMinutes)]
    public async Task GivenBoundaryOffsetThenPreservesIt(int offsetMinutes)
    {
        // Arrange
        long ticks = DateTime.UnixEpoch.Ticks;

        // Act
        var subject = new DateTimeOffsetSurrogate(ticks, offsetMinutes);

        // Assert
        _ = await Assert.That(subject.OffsetMinutes).IsEqualTo(offsetMinutes);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GivenBoundaryTicksThenPreservesThem(bool minimum)
    {
        // Arrange
        long ticks = minimum ? DateTime.MinValue.Ticks : DateTime.MaxValue.Ticks;

        // Act
        var subject = new DateTimeOffsetSurrogate(ticks, 0);

        // Assert
        _ = await Assert.That(subject.Ticks).IsEqualTo(ticks);
    }
}