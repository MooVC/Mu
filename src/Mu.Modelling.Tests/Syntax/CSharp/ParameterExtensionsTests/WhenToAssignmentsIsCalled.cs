namespace Mu.Modelling.Syntax.CSharp.ParameterExtensionsTests;

using System.Collections.Immutable;
using Light.GuardClauses.Exceptions;
using MooVC.Syntax;

public sealed class WhenToAssignmentsIsCalled
{
    [Test]
    public async Task GivenNullOptionsThenIdentifiesTheArgument()
    {
        // Arrange
        Snippet.Options options = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => ImmutableArray<Parameter>.Empty.ToAssignments(options));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(options));
    }

    [Test]
    public async Task GivenNullParameterThenRejectsTheCollection()
    {
        // Arrange
        ImmutableArray<Parameter> parameters = [default!];

        // Act
        ExistingItemException error = Assert.Throws<ExistingItemException>(() => parameters.ToAssignments(Snippet.Options.Default));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(parameters));
        _ = await Assert.That(error.Message).Contains("The parameters must not contain null entries.");
    }
}