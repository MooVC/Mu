namespace Mu.Auditing.AuditHandlerTests;

using Mu.Auditing.Configuration;
using Mu.Communications.Mediation;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("auditor")]
    [Arguments("options")]
    [Arguments("manager")]
    [Arguments("next")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IAuditor auditor = missing == nameof(auditor) ? default! : Substitute.For<IAuditor>();
        AuditOptions options = missing == nameof(options) ? default! : new();
        IScopeManager manager = missing == nameof(manager) ? default! : Substitute.For<IScopeManager>();
        IHandler<TestData.TestMutation, string> next = missing == nameof(next) ? default! : Substitute.For<IHandler<TestData.TestMutation, string>>();

        string expected = missing switch
        {
            nameof(auditor) => AuditHandler_Resources.ConstructorAuditorRequired,
            nameof(manager) => AuditHandler_Resources.ConstructorManagerRequired,
            nameof(options) => AuditHandler_Resources.ConstructorOptionsRequired,
            _ => AuditHandler_Resources.ConstructorNextRequired,
        };

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new AuditHandler<TestData.TestMutation, string>(auditor, options, manager, next));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }
}