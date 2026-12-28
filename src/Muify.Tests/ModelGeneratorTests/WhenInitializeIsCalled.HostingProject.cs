namespace Muify.ModelGeneratorTests;

using System.Reflection;
using Microsoft.CodeAnalysis;

public sealed partial class WhenInitializeIsCalled
{
    private sealed record HostingProject(Assembly Assembly, Compilation Compilation, GeneratorRunResult Result, MetadataReference Reference);
}