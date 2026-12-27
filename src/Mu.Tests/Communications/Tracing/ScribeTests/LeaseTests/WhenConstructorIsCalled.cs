namespace Mu.Communications.Tracing.ScribeTests.LeaseTests;

using System.Reflection;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullLeaseStateThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new Scribe();
        using IDisposable lease = subject.Set(TestData.CreateLedger());
        object? state = default;

        // Act
        TargetInvocationException error = Assert.Throws<TargetInvocationException>(() =>
            _ = Activator.CreateInstance(lease.GetType(), [state]));

        // Assert
        _ = await Assert.That(error.InnerException).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)error.InnerException!).ParamName).IsEqualTo(nameof(state));
    }
}