namespace Mu.Communications.PubSub.SubscriptionTests;

using Light.GuardClauses.Exceptions;
using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed partial class WhenConstructorIsCalled
{
    private const string Name = "account-opened";

    [Test]
    [Arguments("name")]
    [Arguments("fact")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        string name = missing == nameof(name) ? default! : Name;
        Type fact = missing == nameof(fact) ? default! : typeof(TestData.TestFact);

        string expected = missing == nameof(name)
            ? Subscription_Resources.ConstructorNameRequired
            : Subscription_Resources.ConstructorFactRequired;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new Subscription(name, fact));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments(" ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankNameThenIdentifiesTheArgument(string name, Type expected)
    {
        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = new Subscription(name, typeof(TestData.TestFact)));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(name));
        _ = await Assert.That(error.Message).StartsWith(Subscription_Resources.ConstructorNameRequired);
    }

    [Test]
    [Arguments(typeof(string))]
    [Arguments(typeof(Fact))]
    [Arguments(typeof(OpenFact<>))]
    public async Task GivenInvalidFactTypeThenIdentifiesTheArgument(Type fact)
    {
        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = new Subscription(Name, fact));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(fact));
        _ = await Assert.That(error.Message).StartsWith(Subscription_Resources.ConstructorFactInvalid);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task GivenNonPositiveMaximumThenIdentifiesTheArgument(int maxAttempts)
    {
        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new Subscription(Name, typeof(TestData.TestFact), maxAttempts));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(maxAttempts));
        _ = await Assert.That(error.Message).StartsWith(Subscription_Resources.ConstructorMaxAttemptsRequired);
    }

    [Test]
    [Arguments(-1L)]
    [Arguments(2147483648L)]
    public async Task GivenInvalidDelayThenIdentifiesTheArgument(long milliseconds)
    {
        // Arrange
        var retryDelay = TimeSpan.FromMilliseconds(milliseconds);

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new Subscription(Name, typeof(TestData.TestFact), retryDelay: retryDelay));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(retryDelay));
        _ = await Assert.That(error.Message).StartsWith(Subscription_Resources.ConstructorRetryDelayInvalid);
    }
}