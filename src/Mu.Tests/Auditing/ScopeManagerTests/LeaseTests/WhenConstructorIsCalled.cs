namespace Mu.Auditing.ScopeManagerTests.LeaseTests;

using System.Reflection;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullLeaseStateThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new ScopeManager();
        using IDisposable lease = subject.Begin(Scope.External);
        object? state = default;

        // Act
        TargetInvocationException error = Assert.Throws<TargetInvocationException>(() =>
            _ = Activator.CreateInstance(lease.GetType(), [state]));

        // Assert
        _ = await Assert.That(error.InnerException).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)error.InnerException!).ParamName).IsEqualTo(nameof(state));
    }
}