namespace Muify.Semantics.INamedTypeSymbolExtensionsTests;

using Microsoft.CodeAnalysis;

public sealed class WhenGetPoliciesIsCalled
{
    [Test]
    [Arguments("request")]
    [Arguments("fact")]
    [Arguments("identity")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        INamedTypeSymbol request = missing == nameof(request) ? default! : Substitute.For<INamedTypeSymbol>();
        ITypeSymbol fact = missing == nameof(fact) ? default! : Substitute.For<ITypeSymbol>();
        ITypeSymbol identity = missing == nameof(identity) ? default! : Substitute.For<ITypeSymbol>();

        string expected = missing switch
        {
            nameof(request) => INamedTypeSymbolExtensions_Resources.GetPoliciesRequestRequired,
            nameof(fact) => INamedTypeSymbolExtensions_Resources.GetPoliciesFactRequired,
            _ => INamedTypeSymbolExtensions_Resources.GetPoliciesIdentityRequired,
        };

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = request.GetPolicies(fact, identity));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message.StartsWith(expected, StringComparison.Ordinal)).IsTrue();
    }
}