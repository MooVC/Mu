namespace Mu.Modelling.State.ReferenceTests;

using Light.GuardClauses.Exceptions;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenDefaultIdentityThenIdentifiesTheArgument()
    {
        // Arrange
        Guid identity = Guid.Empty;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() => _ = new Reference<Guid>(identity, 0));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
    }

    [Test]
    public async Task GivenValuesThenPropertiesAreAssigned()
    {
        // Act
        Reference<Guid> result = TestData.CreateReference();

        // Assert
        _ = await Assert.That(result.Identity).IsEqualTo(TestData.Identity);
        _ = await Assert.That(result.IsUnspecified).IsFalse();
        _ = await Assert.That(result.Revision).IsEqualTo(3ul);
    }

    [Test]
    public async Task GivenZeroRevisionThenIsUnspecified()
    {
        // Act
        Reference<Guid> result = TestData.CreateReference(revision: 0);

        // Assert
        _ = await Assert.That(result.IsUnspecified).IsTrue();
    }
}