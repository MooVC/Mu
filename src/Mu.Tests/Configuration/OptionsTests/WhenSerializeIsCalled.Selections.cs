namespace Mu.Configuration.OptionsTests;

using System.Reflection;
using System.Text.Json;
using Mu.Auditing.Configuration;
using Mu.Communications.Mediation.Configuration;
using Mu.Persistence;
using Mu.Persistence.Configuration;

public sealed partial class WhenSerializeIsCalled
{
    [Test]
    [Arguments(typeof(ModeType), nameof(ModeType.Hosted))]
    [Arguments(typeof(ModeType), nameof(ModeType.Remote))]
    [Arguments(typeof(IpcType), nameof(IpcType.None))]
    [Arguments(typeof(IpcType), nameof(IpcType.Grpc))]
    [Arguments(typeof(IpcType), nameof(IpcType.WebApi))]
    [Arguments(typeof(AuditorType), nameof(AuditorType.InMemory))]
    [Arguments(typeof(AuditOperationScope), nameof(AuditOperationScope.All))]
    [Arguments(typeof(AuditOperationScope), nameof(AuditOperationScope.External))]
    [Arguments(typeof(MediatorType), nameof(MediatorType.InMemory))]
    [Arguments(typeof(InMemoryStream<Guid>), nameof(InMemoryStream<Guid>.InMemory))]
    public async Task GivenADefinedSelectionWhenDeserializedThenItsJsonStringAndValueArePreserved(Type declaringType, string value)
    {
        // Arrange
        FieldInfo field = declaringType.GetField(value)!;
        object selection = field.GetValue(default)!;
        string expected = JsonSerializer.Serialize(value);

        // Act
        string serialized = JsonSerializer.Serialize(selection, field.FieldType);
        object? result = JsonSerializer.Deserialize(serialized, field.FieldType);

        // Assert
        _ = await Assert.That(serialized).IsEqualTo(expected);
        _ = await Assert.That(result).IsNotNull();
        _ = await Assert.That(result).IsEqualTo(selection);
        _ = await Assert.That(result!.ToString()).IsEqualTo(value);
    }

    [Test]
    [Arguments(typeof(ModeType))]
    [Arguments(typeof(IpcType))]
    [Arguments(typeof(AuditorType))]
    [Arguments(typeof(AuditOperationScope))]
    [Arguments(typeof(MediatorType))]
    [Arguments(typeof(WriteStoreType))]
    public async Task GivenACustomSelectionWhenDeserializedThenItsJsonStringAndValueArePreserved(Type selectionType)
    {
        // Arrange
        const string expected = "\"CustomSelection\"";
        object? selection = JsonSerializer.Deserialize(expected, selectionType);

        // Act
        string serialized = JsonSerializer.Serialize(selection, selectionType);
        object? result = JsonSerializer.Deserialize(serialized, selectionType);

        // Assert
        _ = await Assert.That(serialized).IsEqualTo(expected);
        _ = await Assert.That(result).IsNotNull();
        _ = await Assert.That(result).IsEqualTo(selection);
    }
}