namespace Mu.Infrastructure.Persistence.Marten.KeysTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenDecodeIsCalled
{
    [Test]
    public async Task GivenAKeyFromAnotherCategoryThenRejectsTheKeyBeforeReadingTheIdentity()
    {
        // Arrange
        var subject = new Keys<Guid>(Account.Category, converter: null);
        var other = new Keys<Guid>("payments", converter: null);
        string key = other.Encode(Guid.NewGuid());

        // Act
        SubstringException error = Assert.Throws<SubstringException>(() => subject.Decode(key));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(key));
        _ = await Assert.That(error.Message).StartsWith(Keys_Resources.DecodeKeyInvalid);
    }

    [Test]
    public async Task GivenNullKeyThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new Keys<Guid>(Account.Category, converter: null);
        string key = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => subject.Decode(key));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(key));
        _ = await Assert.That(error.Message).StartsWith(Keys_Resources.DecodeKeyInvalid);
    }
}