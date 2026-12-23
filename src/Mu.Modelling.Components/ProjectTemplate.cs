namespace Mu.Modelling.Components;

using System.Reflection;
using MooVC;
using MooVC.Modelling;
using MooVC.Syntax;
using MooVC.Syntax.Project;
using Mu.Modelling.Components.Syntax.Project;
using Builder = MooVC.Syntax.Builder;
using Extensions = MooVC.Syntax.CSharp.Extensions;

internal static class ProjectTemplate
{
    private static readonly string _monifyVersion = GetVersion("MonifyVersion");
    private static readonly string _muVersion = GetVersion("MuVersion");

    public static File Create(Description description, string name, IEnumerable<string> references, bool executable = false, bool hasLists = false)
    {
        Project project = Builder
            .New<Project>()
            .DescribedAs(description)
            .WithPropertyGroups(group => group
                .WithProperty("TargetFramework", "net10.0")
                .WithProperty("ImplicitUsings", "enable")
                .WithProperty("Nullable", "annotations")
                .ForkOn(
                    _ => executable,
                    @true: properties => properties.WithProperty("OutputType", "Exe"),
                    @false: properties => properties))
            .WithItemGroups(group => group
                .WithPackage(nameof(Mu), package => package.WithMetadata("Version", _muVersion))
                .WithPackage("Muify", package => package
                    .WithMetadata("Version", _muVersion)
                    .WithMetadata("PrivateAssets", "all")
                    .WithMetadata("IncludeAssets", "runtime; build; native; contentfiles; analyzers; buildtransitive"))
                .ForkOn(
                    _ => hasLists,
                    @true: packages => packages.WithPackage("Monify", package => package
                        .WithMetadata("Version", _monifyVersion)
                        .WithMetadata("PrivateAssets", "all")),
                    @false: packages => packages));

        string[] dependencies = references
            .Where(reference => reference != name)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        if (dependencies.Length > 0)
        {
            project = project.WithItemGroups(group => group.Enumerate(
                (dependency, current) => current.WithProject($"../{dependency}/{dependency}.{Extensions.Project}"),
                dependencies));
        }

        return new File(project.ToString(), Extensions.Project, name, $"{Folders.Source}/{name}/");
    }

    private static string GetVersion(string key)
    {
        return typeof(ProjectTemplate).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(attribute => attribute.Key == key).Value!;
    }
}