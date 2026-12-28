namespace Muify.Service.GenerateRegisterModeWhenFeatureVisitedTests;

using Mu.Modelling;
using Mu.Modelling.Testing;

public sealed partial class WhenObserveIsCalled
{
    [Test]
    public async Task GivenTwoPoliciesThenEachIsRegisteredIndependentlyOnlyWhenHosted()
    {
        // Arrange
        const string host = "_ = global::MooVC.Testing.Mechanics.Car.Register.ContainerExtensions.RegisterIpcHost(container, options.Hosted);";

        const string subscriptions = $"""
            _ = global::Mu.Communications.PubSub.Composition.ContainerExtensions.RegisterPolicy<global::MooVC.Testing.Mechanics.Car.Car, global::MooVC.Testing.Mechanics.Car.Registration, global::MooVC.Testing.Mechanics.Car.Register.Registered, global::MooVC.Testing.Mechanics.Car.Register.Audit.RegistrationPolicy>(container);
                            _ = global::Mu.Communications.PubSub.Composition.ContainerExtensions.RegisterPolicy<global::MooVC.Testing.Mechanics.Car.Car, global::MooVC.Testing.Mechanics.Car.Registration, global::MooVC.Testing.Mechanics.Car.Register.Registered, global::MooVC.Testing.Mechanics.Car.Register.Notifications.SendReceipt>(container);
                            {host}
            """;

        string expected = ExpectedRegisterMode.Replace(host, subscriptions, StringComparison.Ordinal);
        var visitor = new GenerateRegisterModeWhenFeatureVisited();

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .HasBase(false)
            .WithPolicies((Name: "Audit.RegistrationPolicy", Qualifier: TestData.Single.Register.Namespace))
            .WithPolicies((Name: "SendReceipt", Qualifier: $"{TestData.Single.Register.Namespace}.Notifications")));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
    }
}