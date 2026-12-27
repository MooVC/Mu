namespace Mu.Modelling.RepresentationTests;

using System.Reflection;
using Mu.Testing;

public sealed class WhenImplicitOperatorToTypeIsCalled
{
    [Test]
    public async Task GivenRepresentationThenReturnsType()
    {
        // Arrange
        Representation subject = typeof(TestData.TestAggregate);

        // Act
        Type result = subject;

        // Assert
        _ = await Assert.That(result).IsEqualTo(typeof(TestData.TestAggregate));
    }

    [Test]
    public async Task GivenNullRepresentationThenIdentifiesTheArgument()
    {
        // Arrange
        Representation model = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Type)model);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(model));
    }

    [Test]
    public async Task GivenUnresolvableNameThenRejectsTheRepresentation()
    {
        // Arrange
        Representation model = new UnresolvableType();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = (Type)model);

        // Assert
        _ = await Assert.That(error.Message).Contains(model.Name);
    }

    private sealed class UnresolvableType()
        : TypeDelegator(typeof(TestData.TestAggregate))
    {
        public override string FullName => $"{base.FullName}Missing";
    }
}