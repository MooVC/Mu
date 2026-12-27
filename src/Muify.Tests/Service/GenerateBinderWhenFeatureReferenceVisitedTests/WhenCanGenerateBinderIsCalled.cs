namespace Muify.Service.GenerateBinderWhenFeatureReferenceVisitedTests;

using Mu.Modelling;

public sealed class WhenCanGenerateBinderIsCalled
{
    [Test]
    public async Task GivenMissingPocoThenIdentifiesTheArgument()
    {
        // Arrange
        Poco poco = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = GenerateBinderWhenFeatureReferenceVisited.CanGenerateBinder(poco));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(poco));
    }
}