namespace Mu.Modelling.RepresentationTests;

using System.Reflection;
using Mu.Modelling.State;
using Mu.Testing;

public sealed class WhenImplicitOperatorFromTypeIsCalled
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

    private abstract record AbstractAggregate(int Value)
        : UnsealedAggregate;

    private record UnsealedAggregate
        : Aggregate;

    private sealed class IncompleteType(string missing)
        : TypeDelegator(typeof(TestData.TestAggregate))
    {
        public override Assembly Assembly => missing == nameof(Assembly) ? default! : base.Assembly;

        public override string? FullName => missing == nameof(FullName) ? default : base.FullName;

        public override string? Namespace => missing == nameof(Namespace) ? default : base.Namespace;
    }
}