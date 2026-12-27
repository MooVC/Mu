namespace Mu.Modelling.Components;

using System.Reflection;
using Light.GuardClauses;
using MooVC;
using MooVC.Modelling;
using MooVC.Syntax;
using MooVC.Syntax.Project;
using Mu.Modelling.Components.Syntax.Project;
using static Mu.Modelling.Components.ProjectTemplate_Resources;
using Builder = MooVC.Syntax.Builder;
using Extensions = MooVC.Syntax.CSharp.Extensions;

/// <summary>
/// Creates SDK-style project files for generated domain and feature projects.
/// </summary>
internal static class ProjectTemplate
{
    private static readonly string _monifyVersion = GetVersion("MonifyVersion");
    private static readonly string _muVersion = GetVersion("MuVersion");

    /// <summary>
    /// Builds a project file with the packages and project references required by its model.
    /// </summary>
    /// <param name="description">The project description to include in the file.</param>
    /// <param name="name">The project name and source directory name.</param>
    /// <param name="references">The names of referenced projects. Duplicates and self-references are omitted.</param>
    /// <param name="executable">Whether to generate an executable project.</param>
    /// <param name="hasLists">Whether to include the Monify dependency for modelled lists.</param>
    /// <returns>The project file and its path under the source directory.</returns>
    public static File Create(Description description, string name, IEnumerable<string> references, bool executable = false, bool hasLists = false)
    {
        _ = description.MustNotBeNull(message: CreateDescriptionRequired);
        _ = name.MustNotBeNullOrWhiteSpace(message: CreateNameRequired);
        _ = references.MustNotBeNull(message: CreateReferencesRequired);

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
            .Select(reference => reference.MustNotBeNullOrWhiteSpace(message: CreateReferenceRequired))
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