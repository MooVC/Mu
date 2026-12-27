namespace Muify.Syntax.CSharp.StructExtensionsTests;

using MooVC.Syntax;
using MooVC.Syntax.CSharp;
using Characteristics = Mu.Modelling.Characteristics;

public sealed class WhenWithBinderIsCalled
{
    [Test]
    [Arguments("@struct")]
    [Arguments("body")]
    [Arguments("characteristics")]
    [Arguments("name")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Struct @struct = missing == "@struct" ? default! : Struct.Undefined;
        Snippet body = missing == nameof(body) ? default! : Snippet.Empty;
        Characteristics characteristics = missing == nameof(characteristics) ? default! : Characteristics.Undefined;
        Name name = missing == nameof(name) ? default! : (Name)"Sample";

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = @struct.WithBinder(body, characteristics, name));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}