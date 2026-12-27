namespace Mu.Communications.PubSub.PolicyTests;

using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullServicesThenIdentifiesTheArgument()
    {
        // Arrange
        IEnumerable<IPolicy<TestData.TestFact, Guid>> services = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new Policy<TestData.TestFact, Guid>(services));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(services));
    }
}