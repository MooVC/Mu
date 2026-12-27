namespace Mu.Configuration.OptionsTests;

using System.Reflection;
using Microsoft.Extensions.Configuration;
using Mu.Auditing.Configuration;
using Mu.Communications.Mediation.Configuration;
using Mu.Persistence;
using Mu.Persistence.Configuration;

public sealed partial class WhenGetIsCalled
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
    public async Task GivenADefinedSelectionThenItsStringValueBindsToTheDefinedRecord(Type declaringType, string value)
    {
        // Arrange
        const string sectionName = "Selection";
        var values = new Dictionary<string, string?> { [sectionName] = value };
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        FieldInfo field = declaringType.GetField(value)!;
        object expected = field.GetValue(default)!;

        // Act
        object? result = configuration.GetSection(sectionName).Get(field.FieldType);

        // Assert
        _ = await Assert.That(result).IsNotNull();
        _ = await Assert.That(result).IsEqualTo(expected);
        _ = await Assert.That(result.ToString()).IsEqualTo(value);
    }

    [Test]
    [Arguments(typeof(ModeType))]
    [Arguments(typeof(IpcType))]
    [Arguments(typeof(AuditorType))]
    [Arguments(typeof(AuditOperationScope))]
    [Arguments(typeof(MediatorType))]
    [Arguments(typeof(WriteStoreType))]
    public async Task GivenACustomSelectionThenItsConfiguredStringValueIsPreserved(Type selectionType)
    {
        // Arrange
        const string sectionName = "Selection";
        const string value = "CustomSelection";
        var values = new Dictionary<string, string?> { [sectionName] = value };
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        // Act
        object? result = configuration.GetSection(sectionName).Get(selectionType);

        // Assert
        _ = await Assert.That(result).IsNotNull();
        _ = await Assert.That(result!.GetType()).IsEqualTo(selectionType);
        _ = await Assert.That(result.ToString()).IsEqualTo(value);
    }

    [Test]
    public async Task GivenOmittedSelectionsThenAllOptionsRetainTheirDefinedDefaults()
    {
        // Arrange
        IConfiguration configuration = new ConfigurationBuilder().Build();

        // Act
        Options feature = configuration.Get<Options>() ?? new();
        AuditOptions audit = configuration.Get<AuditOptions>() ?? new();
        MediationOptions mediation = configuration.Get<MediationOptions>() ?? new();
        WriteStoreOptions writeStore = configuration.Get<WriteStoreOptions>() ?? new();

        // Assert
        _ = await Assert.That(feature.Mode).IsEqualTo(ModeType.Hosted);
        _ = await Assert.That(feature.Hosted.Ipc).IsEqualTo(IpcType.Grpc);
        _ = await Assert.That(feature.Remote.Ipc).IsEqualTo(IpcType.Grpc);
        _ = await Assert.That(audit.Type).IsEqualTo(AuditorType.InMemory);
        _ = await Assert.That(audit.Mutational).IsEqualTo(AuditOperationScope.All);
        _ = await Assert.That(audit.NonMutational).IsEqualTo(AuditOperationScope.External);
        _ = await Assert.That(mediation.Type).IsEqualTo(MediatorType.InMemory);
        _ = await Assert.That(writeStore.Type).IsEqualTo(InMemoryStream<Guid>.InMemory);
    }
}