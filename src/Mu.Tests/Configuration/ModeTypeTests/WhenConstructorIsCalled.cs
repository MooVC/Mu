namespace Mu.Configuration.ModeTypeTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments(nameof(ModeType.Hosted))]
    [Arguments(nameof(ModeType.Remote))]
    public async Task GivenADefinedValueThenASeparateInstanceEqualsTheStaticSelection(string value)
    {
        // Arrange
        ModeType expected = value == nameof(ModeType.Hosted) ? ModeType.Hosted : ModeType.Remote;

        // Act
        var result = new ModeType(value);

        // Assert
        _ = await Assert.That(ReferenceEquals(result, expected)).IsFalse();
        _ = await Assert.That(result).IsEqualTo(expected);
        _ = await Assert.That(result.GetHashCode()).IsEqualTo(expected.GetHashCode());
        _ = await Assert.That(result.ToString()).IsEqualTo(value);
    }

    [Test]
    public async Task GivenDifferentValuesThenTheSelectionsAreNotEqual()
    {
        // Arrange
        var hosted = new ModeType(nameof(ModeType.Hosted));
        var remote = new ModeType(nameof(ModeType.Remote));

        // Act
        bool result = hosted == remote;

        // Assert
        _ = await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task GivenACustomValueThenItsUnderlyingStringIsPreserved()
    {
        // Arrange
        const string value = "CustomMode";

        // Act
        ModeType result = value;

        // Assert
        string restored = result;
        _ = await Assert.That(restored).IsEqualTo(value);
        _ = await Assert.That(result.ToString()).IsEqualTo(value);
    }
}