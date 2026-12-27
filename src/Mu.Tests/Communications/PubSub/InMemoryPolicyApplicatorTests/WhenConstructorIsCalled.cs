namespace Mu.Communications.PubSub.InMemoryPolicyApplicatorTests;

using Microsoft.Extensions.DependencyInjection;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("directory")]
    [Arguments("factory")]
    [Arguments("subscribers")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IPolicyDirectory directory = missing == nameof(directory) ? default! : Substitute.For<IPolicyDirectory>();
        IServiceScopeFactory factory = missing == nameof(factory) ? default! : Substitute.For<IServiceScopeFactory>();
        IEnumerable<ISubscriber> subscribers = missing == nameof(subscribers) ? default! : [];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new InMemoryPolicyApplicator(directory, factory, subscribers));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}