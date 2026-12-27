namespace Mu.Modelling.Components;

using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Light.GuardClauses;
using MooVC.Modelling;
using MooVC.Syntax;
using static Mu.Modelling.Components.Solution_Resources;
using Extensions = MooVC.Syntax.CSharp.Extensions;
using ModellingFeature = Mu.Modelling.Feature;

/// <summary>
/// Collects projects from the model into a solution file.
/// </summary>
internal sealed class Solution
    : IModelVisitor<Model.Graph.Areas, File>
{
    /// <inheritdoc />
    public async IAsyncEnumerable<File> Observe(Model.Graph.Areas instance, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        Model model = instance._Root;

        if (model.IsUndefined)
        {
            yield break;
        }

        var modelNamespace = new Qualifier(ImmutableArray.Create(model.Company, model.Name)
            .AddRange(model.Scope.ToImmutableArray()));

        string[] projects = GetProjects(instance, modelNamespace, cancellationToken)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(project => project, StringComparer.Ordinal)
            .ToArray();

        var content = new XElement(nameof(Solution));

        if (projects.Length > 0)
        {
            content.Add(new XElement(
                "Folder",
                new XAttribute("Name", $"/{Folders.Source}/"),
                projects.Select(project => new XElement(
                    "Project",
                    new XAttribute("Path", $"{Folders.Source}/{project}/{project}.{Extensions.Project}")))));
        }

        cancellationToken.ThrowIfCancellationRequested();

        yield return new File(content.ToString(), "slnx", modelNamespace.ToString(), string.Empty);
    }

    private static IEnumerable<string> GetProjects(Model.Graph.Areas areas, Qualifier modelNamespace, CancellationToken cancellationToken)
    {
        foreach (Area area in areas._Value)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Qualifier areaNamespace = modelNamespace.Append(area.Name);

            yield return areaNamespace;

            foreach (Unit unit in area.Units)
            {
                cancellationToken.ThrowIfCancellationRequested();

                Qualifier unitNamespace = areaNamespace.Append(unit.Name);

                yield return unitNamespace;

                foreach (ModellingFeature feature in unit.Features)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    yield return unitNamespace.Append(feature.Name);
                }
            }
        }
    }
}