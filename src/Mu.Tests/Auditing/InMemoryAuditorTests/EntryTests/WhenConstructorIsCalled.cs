namespace Mu.Auditing.InMemoryAuditorTests.EntryTests;

using Light.GuardClauses.Exceptions;
using Mu.Communications.Messaging;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenEmptyEntryIdentityThenIdentifiesTheArgument()
    {
        // Arrange
        Guid identity = Guid.Empty;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() => _ = new InMemoryAuditor.Entry(identity, TestData.CreateEvent()));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(InMemoryAuditor.Entry.Identity));
    }

    [Test]
    public async Task GivenNullEntryMessageThenIdentifiesTheArgument()
    {
        // Arrange
        Message message = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new InMemoryAuditor.Entry(TestData.Identity, message));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(InMemoryAuditor.Entry.Message));
    }
}