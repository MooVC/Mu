namespace Mu.Configuration.IConfigurationExtensionsTests;

using Microsoft.Extensions.Configuration;

public sealed class WhenGetSectionIsCalled
{
    private const string ConfiguredValue = "The configured section value.";

    [Test]
    public async Task GivenFeatureOptionsThenTheFeatureNameIdentifiesTheSection()
    {
        const string expectedSection = "Open";

        await AssertSection<OpenOptions>(expectedSection);
    }

    [Test]
    public async Task GivenCustomOptionsThenTheCustomNameIdentifiesTheSection()
    {
        const string expectedSection = "Custom";

        await AssertSection<CustomOptions>(expectedSection);
    }

    [Test]
    public async Task GivenGenericOptionsThenTheSectionNameOmitsArityAndSuffix()
    {
        const string expectedSection = "Generic";

        await AssertSection<GenericOptions<string>>(expectedSection);
    }

    [Test]
    public async Task GivenANameWithoutTheSuffixThenTheNameIsPreserved()
    {
        const string expectedSection = "Settings";

        await AssertSection<Settings>(expectedSection);
    }

    [Test]
    public async Task GivenOptionsWithinTheNameThenTheNameIsPreserved()
    {
        const string expectedSection = "OptionsSettings";

        await AssertSection<OptionsSettings>(expectedSection);
    }

    [Test]
    public async Task GivenRepeatedOptionsSuffixesThenOnlyTheFinalSuffixIsRemoved()
    {
        const string expectedSection = "RepeatedOptions";

        await AssertSection<RepeatedOptionsOptions>(expectedSection);
    }

    [Test]
    public async Task GivenOnlyTheOptionsSuffixThenTheSectionNameRemainsNonempty()
    {
        const string expectedSection = "Options";

        await AssertSection<Options>(expectedSection);
    }

    [Test]
    public async Task GivenADifferentlyCasedSuffixThenTheNameIsPreserved()
    {
        const string expectedSection = "Lowercaseoptions";

        await AssertSection<Lowercaseoptions>(expectedSection);
    }

    [Test]
    public async Task GivenANullConfigurationThenThrowsArgumentNullExceptionWithAMessage()
    {
        // Arrange
        const string parameterName = "configuration";
        IConfiguration configuration = default!;

        // Act
        ArgumentNullException? exception = default;

        try
        {
            _ = configuration.GetSection<OpenOptions>();
        }
        catch (ArgumentNullException failure)
        {
            exception = failure;
        }

        // Assert
        _ = await Assert.That(exception).IsNotNull();
        _ = await Assert.That(exception!.ParamName).IsEqualTo(parameterName);
        _ = await Assert.That(exception.Message).IsNotEqualTo(string.Empty);
    }

    private static async Task AssertSection<TOptions>(string expectedSection)
    {
        // Arrange
        var values = new Dictionary<string, string?>
        {
            [expectedSection] = ConfiguredValue,
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        // Act
        IConfigurationSection result = configuration.GetSection<TOptions>();

        // Assert
        _ = await Assert.That(result.Path).IsEqualTo(expectedSection);
        _ = await Assert.That(result.Value).IsEqualTo(ConfiguredValue);
    }

    public sealed record CustomOptions(string Value);

    public sealed record GenericOptions<T>(T Value);

    public sealed record Lowercaseoptions(string Value);

    public sealed record OpenOptions(string Value);

    public sealed record OptionsSettings(string Value);

    public sealed record RepeatedOptionsOptions(string Value);

    public sealed record Settings(string Value);
}