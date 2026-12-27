namespace Mu.Modelling.ParameterTests;

using MooVC.Syntax.CSharp;
using Parameter = Mu.Modelling.Parameter;

public sealed class WhenImplicitOperatorIsCalled
{
    [Test]
    [Arguments(nameof(Parameter.Name))]
    [Arguments(nameof(Parameter.Type))]
    public async Task GivenMissingTupleElementThenIdentifiesTheElement(string missing)
    {
        // Arrange
        Variable name = missing == nameof(Parameter.Name) ? default! : (Variable)"Value";
        Symbol type = missing == nameof(Parameter.Type) ? default! : (Symbol)typeof(string);
        (Variable Name, Symbol Type) source = (name, type);

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Parameter)source);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo($"{nameof(source)}.{missing}");
    }
}