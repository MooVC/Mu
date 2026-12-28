namespace Muify.Semantics.CompilationExtensionTests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using MooVC.Syntax.CSharp;
using Mu.Modelling;

public sealed partial class WhenParseFeatureModelIsCalled
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAReferencedUnitWhenTheFactIsDeclaredOrGeneratedThenOnlyAccessibleMatchingPoliciesAreDiscovered(bool declared)
    {
        // Arrange
        const string domainName = "MooVC.Testing.Mechanics.Car";

        const string domainSource = """
            namespace Muify.Domain
            {
                public sealed class UnitAttribute<TIdentity> : System.Attribute;
            }

            namespace MooVC.Testing.Mechanics.Car
            {
                [Muify.Domain.Unit<Registration>]
                public sealed record Car;

                public readonly record struct Registration(int Number);
            }
            """;

        string source = $$"""
            namespace Mu.Communications.PubSub
            {
                public interface IPolicy<TFact, TIdentity>;
            }

            namespace MooVC.Testing.Mechanics.Car.Register
            {
                using Mu.Communications.PubSub;

                [Muify.Service.Creational<Registered>]
                public sealed partial record Register;

                {{(declared ? "public sealed record Registered;" : string.Empty)}}

                public abstract class Policy : IPolicy<Registered, Registration>;

                public sealed class Direct : Policy;

                public sealed class Generic<T> : Policy;

                public sealed class WrongIdentity : IPolicy<Registered, System.Guid>;

                public sealed class WrongFact : IPolicy<Other.Registered, Registration>;

                public sealed class WrongContract : Other.IPolicy<Registered, Registration>;

                file sealed class FileLocal : Policy;

                public static class Audit
                {
                    internal sealed class Log : Policy;

                    private sealed class Hidden : Policy;
                }

                public static class GenericContainer<T>
                {
                    public sealed class Nested : Policy;
                }

                namespace Notifications
                {
                    public sealed class Email : Policy;
                }
            }

            namespace MooVC.Testing.Mechanics.Car.Other
            {
                public sealed record Registered;

                public interface IPolicy<TFact, TIdentity>;

                public sealed class Outside : Register.Policy;
            }
            """;

        var domain = CSharpCompilation.Create(
            domainName,
            [CSharpSyntaxTree.ParseText(domainSource)],
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var feature = CSharpCompilation.Create(
            AssemblyName,
            [CSharpSyntaxTree.ParseText(SupportSource), CSharpSyntaxTree.ParseText(source)],
            _references.Append(domain.ToMetadataReference()),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        Qualification[] expected =
        [
            (Name: "Audit.Log", Qualifier: AssemblyName),
            (Name: "Direct", Qualifier: AssemblyName),
            (Name: "Email", Qualifier: $"{AssemblyName}.Notifications"),
        ];

        // Act
        Feature result = feature.ParseFeatureModel((Area: "Mechanics", Feature: "Register", Unit: "Car"));

        // Assert
        _ = await Assert.That(result.Metadata.Policies).IsEquivalentTo(expected);
    }
}