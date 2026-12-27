namespace Mu.Infrastructure.Persistence.Marten.KeysTests;

using System.Text.Json.Serialization;
using Light.GuardClauses.Exceptions;

public sealed class WhenEncodeIsCalled
{
    [Test]
    public async Task GivenDefaultIdentityThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new Keys<Guid>(Account.Category, converter: null);
        Guid identity = Guid.Empty;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() => subject.Encode(identity));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
        _ = await Assert.That(error.Message).StartsWith(Keys_Resources.EncodeIdentityInvalid);
    }

    [Test]
    public async Task GivenIdentityThatCannotRoundTripThenRejectsTheIdentity()
    {
        // Arrange
        var subject = new Keys<HiddenIdentity>(Account.Category, converter: null);
        var identity = new HiddenIdentity(Guid.NewGuid());

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => subject.Encode(identity));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
        _ = await Assert.That(error.Message).StartsWith(Keys_Resources.EncodeIdentityInvalid);
    }

    private readonly record struct HiddenIdentity([property: JsonIgnore] Guid Value);
}