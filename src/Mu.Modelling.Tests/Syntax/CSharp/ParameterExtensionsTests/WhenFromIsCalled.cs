namespace Mu.Modelling.Syntax.CSharp.ParameterExtensionsTests;

using MooVC.Syntax;
using Declaration = MooVC.Syntax.CSharp.Parameter;
using Symbol = MooVC.Syntax.CSharp.Symbol;
using Variable = MooVC.Syntax.CSharp.Variable;

public sealed class WhenFromIsCalled
{
    [Test]
    [Arguments("parameter")]
    [Arguments("attribute")]
    public async Task GivenMissingArgumentWithAttributeThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Declaration parameter = missing == nameof(parameter) ? default! : Declaration.Undefined;
        Attribute attribute = missing == nameof(attribute) ? default! : Attribute.Undefined;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => parameter.From(attribute));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("parameter")]
    [Arguments("source")]
    public async Task GivenMissingArgumentWithParameterThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Declaration parameter = missing == nameof(parameter) ? default! : Declaration.Undefined;
        Parameter source = missing == nameof(source) ? default! : Parameter.Undefined;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => parameter.From(source));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("parameter")]
    [Arguments("result")]
    public async Task GivenMissingArgumentWithResultThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Declaration parameter = missing == nameof(parameter) ? default! : Declaration.Undefined;
        Result result = missing == nameof(result) ? default! : Result.Undefined;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => parameter.From(result));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("@default")]
    [Arguments("description")]
    [Arguments("name")]
    [Arguments("type")]
    public async Task GivenMissingParameterPropertyThenIdentifiesTheProperty(string missing)
    {
        // Arrange
        var source = new Parameter
        {
            Default = missing == "@default" ? default! : Snippet.Empty,
            Description = missing == "description" ? default! : Description.Undescribed,
            Name = missing == "name" ? default! : (Variable)"value",
            Type = missing == "type" ? default! : (Symbol)typeof(string),
        };

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Declaration.Undefined.From(source));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}