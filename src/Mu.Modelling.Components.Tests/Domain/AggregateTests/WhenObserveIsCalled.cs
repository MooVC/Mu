namespace Mu.Modelling.Components.Domain.AggregateTests;

using System.Collections.Generic;
using System.Threading.Tasks;
using MooVC.Modelling;
using Mu.Modelling.Testing;

public sealed class WhenObserveIsCalled
{
    [Test]
    public async Task GivenNullInstanceThenRejectsItBeforeGeneratingCode()
    {
        // Arrange
        var visitor = new Aggregate();
        Model.Graph.Areas.Area.Units.Unit instance = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            visitor.Observe(instance, CancellationToken.None).FirstAsync().AsTask());

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(instance));
    }

    [Test]
    public async Task GivenAUnitThenAggregateDefinitionIsReturned()
    {
        // Arrange
        var visitor = new Aggregate();

        const string content = """
            namespace MooVC.Testing.Mechanics.Car;

            using System;
            using System.Collections.Immutable;
            using System.ComponentModel;
            using Muify.Domain;

            [Description("Represents a Vehicle that has utilizes the services of the Mechanics")]
            [Unit<Registration>]
            public sealed partial record Car
            {
                [Description("The Number of Passenger Doors")]
                public byte Doors { get; init; }

                [Description("The Manufacturer of the Car")]
                public string Make { get; init; }

                [Description("The Manufacturer Ascribed Name")]
                public string Model { get; init; }

                [Description("The Wheels Attached to the Car")]
                public ImmutableArray<Wheel> Wheels { get; init; }
            }
            """;

        var expected = new File(content, "cs", "Car", "src/MooVC.Testing.Mechanics.Car/");

        // Act
        IAsyncEnumerable<File> results = visitor.Observe(TestData.Single.Car, CancellationToken.None);

        // Assert
        _ = await Assert.That(results).HasCount(1);
        File item = await results.FirstAsync();
        _ = await Assert.That(item).IsEqualTo(expected);
    }
}