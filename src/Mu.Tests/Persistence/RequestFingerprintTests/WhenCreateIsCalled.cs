namespace Mu.Persistence.RequestFingerprintTests;

using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed class WhenCreateIsCalled
{
    [Test]
    public async Task GivenNewIdentityThenOnlyTheOperationKeyChanges()
    {
        // Arrange
        var first = new TestData.TestCreational(TestData.Identity, TestData.ProposedAt);
        var next = new TestData.TestCreational(TestData.AlternateIdentity, TestData.ProposedAt);

        // Act
        string original = RequestFingerprint.Create(first);
        string other = RequestFingerprint.Create(next);

        // Assert
        _ = await Assert.That(other).IsEqualTo(original);
    }

    [Test]
    public async Task GivenAnotherProposalTimeThenTheFingerprintChanges()
    {
        // Arrange
        var first = new TestData.TestCreational(TestData.Identity, TestData.ProposedAt);
        var next = new TestData.TestCreational(TestData.Identity, TestData.PreparedAt);

        // Act
        string original = RequestFingerprint.Create(first);
        string other = RequestFingerprint.Create(next);

        // Assert
        _ = await Assert.That(other).IsNotEqualTo(original);
    }

    [Test]
    public async Task GivenCollectionsThenObjectOrderIsIgnoredAndSequenceOrderIsSignificant()
    {
        // Arrange
        int[] values = [TestData.FactValue, TestData.AlternateValue];
        var first = new Request(new() { ["a"] = values, ["b"] = [] });
        Request same = first with { Items = new() { ["b"] = [], ["a"] = values } };
        Request changed = first with { Items = new() { ["a"] = [.. values.Reverse()], ["b"] = [] } };

        // Act
        string original = RequestFingerprint.Create(first);
        string reordered = RequestFingerprint.Create(same);
        string other = RequestFingerprint.Create(changed);

        // Assert
        _ = await Assert.That(reordered).IsEqualTo(original);
        _ = await Assert.That(other).IsNotEqualTo(original);
    }

    private sealed record Request(Dictionary<string, int[]> Items)
        : Creational<TestData.TestAggregate>;
}