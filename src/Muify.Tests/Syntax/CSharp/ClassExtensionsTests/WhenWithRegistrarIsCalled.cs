namespace Muify.Syntax.CSharp.ClassExtensionsTests;

using MooVC.Syntax;
using MooVC.Syntax.CSharp;

public sealed class WhenWithRegistrarIsCalled
{
    [Test]
    [Arguments("@class")]
    [Arguments("body")]
    [Arguments("name")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Class @class = missing == "@class" ? default! : Class.Undefined;
        Snippet body = missing == nameof(body) ? default! : Snippet.Empty;
        Name name = missing == nameof(name) ? default! : (Name)"Sample";

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = @class.WithRegistrar(body, name));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}