namespace Mu.Modelling.Components.Domain.ProjectTests;

using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using System.Xml.Linq;
using MooVC.Modelling;
using Mu.Modelling.Testing;

public sealed class WhenObserveIsCalled
{
    [Test]
    public async Task GivenAUnitWithListsThenTheProjectReferencesMonify()
    {
        // Arrange
        var visitor = new Project();

        // Act
        File file = await visitor.Observe(TestData.Single.Car, CancellationToken.None).FirstAsync();

        // Assert
        XElement reference = await Assert.That(XDocument.Parse(file.Content)
            .Descendants("PackageReference")
            .Where(item => item.Attribute("Include")?.Value == "Monify")).HasSingleItem();

        _ = await Assert.That(reference.Element("Version")?.Value).IsNotNullOrWhiteSpace();
        _ = await Assert.That(reference.Element("PrivateAssets")?.Value).IsEqualTo("all");
    }

    [Test]
    public async Task GivenAnAreaThenProjectDefinitionIsReturned()
    {
        // Arrange
        var visitor = new Project();

        string? version = typeof(Project).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(attribute => attribute.Key == "MuVersion").Value;

        string content = $$"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <Description>Represents a Mechanics Shop</Description>
              </PropertyGroup>
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>annotations</Nullable>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Mu">
                  <Version>{{version}}</Version>
                </PackageReference>
                <PackageReference Include="Muify">
                  <Version>{{version}}</Version>
                  <PrivateAssets>all</PrivateAssets>
                  <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
                </PackageReference>
              </ItemGroup>
            </Project>
            """;

        var expected = new File(content, "csproj", "MooVC.Testing.Mechanics", "src/MooVC.Testing.Mechanics/");

        // Act
        IAsyncEnumerable<File> results = visitor.Observe(TestData.Single.Mechanics, CancellationToken.None);

        // Assert
        _ = await Assert.That(results).HasCount(1);
        File item = await results.FirstAsync();
        _ = await Assert.That(item).IsEqualTo(expected);
    }
}