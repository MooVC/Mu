namespace Mu.Modelling.ModelTests.OptionsTests.GithubOptionsTests;

using System.Text.Json;
using Light.GuardClauses.Exceptions;
using static Mu.Modelling.Options;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankReferenceThenRejectsTheReference(string reference, Type expected)
    {
        // Arrange
        GithubOptions defaults = GithubOptions.Default;

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new GithubOptions(defaults.ApiBaseAddress, defaults.Json, defaults.Owner, defaults.Repository, reference, defaults.Token));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(reference));
        _ = await Assert.That(error.Message).Contains("The branch, tag or commit must be provided.");
    }

    [Test]
    [Arguments("apiBaseAddress", "The GitHub API base address must be an absolute URI.")]
    [Arguments("json", "The JSON serializer options must be provided.")]
    [Arguments("owner", "The repository owner must be provided.")]
    [Arguments("repository", "The repository name must be provided.")]
    [Arguments("reference", "The branch, tag or commit must be provided.")]
    [Arguments("token", "The access token must be provided. Use an empty string for anonymous access.")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing, string message)
    {
        // Arrange
        GithubOptions defaults = GithubOptions.Default;
        string apiBaseAddress = missing == nameof(apiBaseAddress) ? default! : defaults.ApiBaseAddress;
        JsonSerializerOptions json = missing == nameof(json) ? default! : defaults.Json;
        string owner = missing == nameof(owner) ? default! : defaults.Owner;
        string repository = missing == nameof(repository) ? default! : defaults.Repository;
        string reference = missing == nameof(reference) ? default! : defaults.Reference;
        string token = missing == nameof(token) ? default! : defaults.Token;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new GithubOptions(apiBaseAddress, json, owner, repository, reference, token));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).Contains(message);
    }

    [Test]
    public async Task GivenRelativeBaseAddressThenRejectsTheAddress()
    {
        // Arrange
        const string apiBaseAddress = "api/v3";
        GithubOptions defaults = GithubOptions.Default;

        // Act
        InvalidUriException error = Assert.Throws<InvalidUriException>(() =>
            _ = new GithubOptions(apiBaseAddress, defaults.Json, defaults.Owner, defaults.Repository, defaults.Reference, defaults.Token));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(apiBaseAddress));
        _ = await Assert.That(error.Message).Contains("The GitHub API base address must be an absolute URI.");
    }

    [Test]
    public async Task GivenBlankRepositoryThenMirroringRemainsDisabled()
    {
        // Arrange
        GithubOptions defaults = GithubOptions.Default;

        // Act
        var options = new GithubOptions(defaults.ApiBaseAddress, defaults.Json, defaults.Owner, string.Empty, defaults.Reference, string.Empty);

        // Assert
        _ = await Assert.That(options.IsConfigured).IsFalse();
    }
}