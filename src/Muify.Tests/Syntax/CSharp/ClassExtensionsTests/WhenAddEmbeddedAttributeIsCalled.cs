namespace Muify.Syntax.CSharp.ClassExtensionsTests;

using MooVC.Syntax.CSharp;

public sealed class WhenAddEmbeddedAttributeIsCalled
{
    [Test]
    public async Task GivenMissingClassThenIdentifiesTheArgument()
    {
        // Arrange
        Class @class = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = @class.AddEmbeddedAttribute());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo("@class");
    }
}