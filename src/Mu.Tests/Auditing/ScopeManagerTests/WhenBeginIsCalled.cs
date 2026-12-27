namespace Mu.Auditing.ScopeManagerTests;

using Light.GuardClauses.Exceptions;

public sealed class WhenBeginIsCalled
{
    [Test]
    public async Task GivenUndefinedScopeThenPreservesTheCurrentScope()
    {
        // Arrange
        const Scope scope = (Scope)(-1);
        var subject = new ScopeManager();
        using IDisposable current = subject.Begin(Scope.Internal);

        // Act
        EnumValueNotDefinedException error = Assert.Throws<EnumValueNotDefinedException>(() => subject.Begin(scope));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(scope));
        _ = await Assert.That(error.Message).StartsWith(ScopeManager_Resources.BeginScopeInvalid);
        _ = await Assert.That(subject.Scope).IsEqualTo(Scope.Internal);
    }
}