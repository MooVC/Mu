namespace Mu.Communications.PubSub.IdentityConfirmationPolicyTests;

using Mu.Modelling.Services;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullAllocatorThenIdentifiesTheArgument()
    {
        // Arrange
        IAllocator<Guid> allocator = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new IdentityConfirmationPolicy<TestData.TestAggregate, TestData.TestFact, Guid>(allocator));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(allocator));
    }
}