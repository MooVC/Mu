namespace Mu.Modelling.AttributeTests;

using MooVC.Syntax;
using Symbol = MooVC.Syntax.CSharp.Symbol;

public sealed class WhenImplicitOperatorIsCalled
{
    [Test]
    [Arguments(nameof(Attribute.Name))]
    [Arguments(nameof(Attribute.Type))]
    public async Task GivenMissingTupleElementThenIdentifiesTheElement(string missing)
    {
        // Arrange
        Name name = missing == nameof(Attribute.Name) ? default! : (Name)"Value";
        Symbol type = missing == nameof(Attribute.Type) ? default! : (Symbol)typeof(string);
        (Name Name, Symbol Type) source = (name, type);

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Attribute)source);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo($"{nameof(source)}.{missing}");
    }
}