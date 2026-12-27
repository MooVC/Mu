namespace Mu.Communications.Tracing.LedgerTests;

using Light.GuardClauses.Exceptions;
using Mu.Testing;

public sealed class WhenNextIsCalled
{
    [Test]
    public async Task GivenCausationThenReturnsLedgerWithSameCorrelation()
    {
        // Arrange
        Ledger subject = TestData.CreateLedger();

        // Act
        Ledger result = subject.Next(TestData.AlternateIdentity);

        // Assert
        _ = await Assert.That(result.Causation).IsEqualTo(TestData.AlternateIdentity);
        _ = await Assert.That(result.Correlation).IsEqualTo(subject.Correlation);
    }

    [Test]
    public async Task GivenEmptyCausationThenIdentifiesTheArgument()
    {
        // Arrange
        Ledger subject = TestData.CreateLedger();
        Guid causation = Guid.Empty;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() => subject.Next(causation));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(causation));
    }
}