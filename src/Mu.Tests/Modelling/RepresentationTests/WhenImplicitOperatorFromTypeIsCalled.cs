namespace Mu.Modelling.RepresentationTests;

using Mu.Testing;

public sealed partial class WhenImplicitOperatorFromTypeIsCalled
{
    [Test]
    public async Task GivenAggregateTypeThenReturnsRepresentation()
    {
        // Arrange
        Type type = typeof(TestData.TestAggregate);

        // Act
        Representation result = type;

        // Assert
        _ = await Assert.That(result.Assembly).IsEqualTo(type.Assembly.GetName().Name);
        _ = await Assert.That(result.Name).IsEqualTo(type.FullName![(type.Namespace!.Length + 1)..]);
        _ = await Assert.That(result.Namespace).IsEqualTo(type.Namespace);
    }

    [Test]
    [Arguments(typeof(string))]
    [Arguments(typeof(AbstractAggregate))]
    [Arguments(typeof(UnsealedAggregate))]
    public async Task GivenInvalidAggregateTypeThenIdentifiesTheArgument(Type type)
    {
        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = (Representation)type);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
    }

    [Test]
    [Arguments(nameof(Type.Assembly))]
    [Arguments(nameof(Type.FullName))]
    [Arguments(nameof(Type.Namespace))]
    public async Task GivenMissingTypeMetadataThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Type type = new IncompleteType(missing);

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = (Representation)type);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
    }

    [Test]
    public async Task GivenNullTypeThenIdentifiesTheArgument()
    {
        // Arrange
        Type type = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = (Representation)type);

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(type));
    }
}