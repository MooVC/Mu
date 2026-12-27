namespace Mu.Infrastructure.Persistence.Marten.KeysTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments(default, typeof(ArgumentNullException))]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments(" ", typeof(WhiteSpaceStringException))]
    public async Task GivenInvalidCategoryThenIdentifiesTheArgument(string? category, Type expected)
    {
        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = new Keys<Guid>(category!, converter: null));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(category));
        _ = await Assert.That(error.Message).StartsWith(Keys_Resources.ConstructorCategoryRequired);
    }
}