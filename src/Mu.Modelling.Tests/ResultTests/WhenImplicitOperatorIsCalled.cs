namespace Mu.Modelling.ResultTests;

using MooVC.Syntax;
using Symbol = MooVC.Syntax.CSharp.Symbol;

public sealed class WhenImplicitOperatorIsCalled
{
    [Test]
    [Arguments(nameof(Result.Name))]
    [Arguments(nameof(Result.Type))]
    public async Task GivenMissingTupleElementThenIdentifiesTheElement(string missing)
    {
        // Arrange
        Name name = missing == nameof(Result.Name) ? default! : (Name)"Value";
        Symbol type = missing == nameof(Result.Type) ? default! : (Symbol)typeof(string);
        (Name Name, Symbol Type) source = (name, type);

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Result)source);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo($"{nameof(source)}.{missing}");
    }
}