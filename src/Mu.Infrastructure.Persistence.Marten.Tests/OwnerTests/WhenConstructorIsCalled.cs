namespace MooVC.Testing.Modelling.Account.OwnerTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullNameThenIdentifiesTheArgument()
    {
        // Arrange
        string name = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new Owner(name));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(Owner.Name));
    }

    [Test]
    public async Task GivenEmptyNameThenRepresentsAnUnspecifiedOwner()
    {
        // Act
        var owner = new Owner(string.Empty);

        // Assert
        _ = await Assert.That(owner).IsEqualTo(Owner.Unspecified);
    }
}