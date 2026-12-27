namespace Mu.Infrastructure.Persistence.Marten.FactTests;

using System.Text.Json;
using Light.GuardClauses.Exceptions;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments(default, typeof(ArgumentNullException))]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenInvalidAliasThenRejectsTheAlias(string? alias, Type expected)
    {
        // Arrange
        DateTimeOffset now = DateTimeOffset.UtcNow;
        JsonElement data = JsonSerializer.SerializeToElement(new Account.Credited(1));

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new Fact(alias!, now, Guid.NewGuid(), now, data));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(Fact.Alias));
        _ = await Assert.That(error.Message).StartsWith(Fact_Resources.ConstructorAliasRequired);
    }

    [Test]
    public async Task GivenUndefinedPayloadThenRejectsTheData()
    {
        // Arrange
        DateTimeOffset now = DateTimeOffset.UtcNow;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() =>
            _ = new Fact(Account.CreditAlias, now, Guid.NewGuid(), now, default));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(Fact.Data));
        _ = await Assert.That(error.Message).StartsWith(Fact_Resources.ConstructorDataRequired);
    }
}