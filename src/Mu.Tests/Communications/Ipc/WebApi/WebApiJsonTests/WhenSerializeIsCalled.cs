namespace Mu.Communications.Ipc.WebApi.WebApiJsonTests;

using System.Text.Json;
using System.Text.Json.Serialization;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Testing;

public sealed class WhenSerializeIsCalled
{
    [Test]
    public async Task GivenTransitionalRequestThenCausationAndTargetIdentityAndRevisionArePreserved()
    {
        // Arrange
        Reference<Guid> target = TestData.CreateReference();
        var request = new Transition(target);

        // Act
        string json = JsonSerializer.Serialize(request, WebApiJson.Options);
        Transition restored = JsonSerializer.Deserialize<Transition>(json, WebApiJson.Options)!;

        // Assert
        _ = await Assert.That(restored.Identity).IsEqualTo(request.Identity);
        _ = await Assert.That(restored.Proposed).IsEqualTo(request.Proposed);
        _ = await Assert.That(restored.Target).IsEqualTo(target);
        _ = await Assert.That(restored.Target.Identity).IsEqualTo(target.Identity);
        _ = await Assert.That(restored.Target.Revision).IsEqualTo(target.Revision);
    }

    public sealed record Transition : Transitional<TestData.TestAggregate, Guid>
    {
        [JsonConstructor]
        public Transition()
            : base(target: default)
        {
        }

        public Transition(Reference<Guid> target)
            : base(target)
        {
        }
    }
}