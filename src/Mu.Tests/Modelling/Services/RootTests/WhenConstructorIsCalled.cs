namespace Mu.Modelling.Services.RootTests;

using Mu.Modelling.Integrity;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("invariants")]
    [Arguments("transforms")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IEnumerable<IInvariant<TestData.TestAggregate, TestData.TestMutation>> invariants = missing == nameof(invariants) ? default! : [];
        IEnumerable<ITransform<TestData.TestAggregate, TestData.TestFact>> transforms = missing == nameof(transforms) ? default! : [];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new Root<TestData.TestAggregate, TestData.TestFact, TestData.TestMutation>(invariants, transforms));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}