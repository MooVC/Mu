namespace Mu.Modelling.Components.Domain;

using System.Runtime.CompilerServices;
using MooVC.Modelling;

/// <summary>
/// Creates the shared area and unit project files with their model dependencies.
/// </summary>
internal sealed class Project
    : IModelVisitor<Model.Graph.Areas.Area, File>,
      IModelVisitor<Model.Graph.Areas.Area.Units.Unit, File>
{
    /// <inheritdoc />
    public async IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area instance, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return ProjectTemplate.Create(
            instance._Value.Description,
            instance.ProjectName,
            instance.Projects.Select(project => project.ToString()),
            hasLists: !instance._Value.Lists.IsDefaultOrEmpty);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit instance, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        IEnumerable<string> references = instance.Projects.Select(project => project.ToString());

        if (instance.HasKernel || !instance.Units.Area._Value.Lists.IsDefaultOrEmpty)
        {
            references = references.Append(instance.KernelName);
        }

        yield return ProjectTemplate.Create(
            instance._Value.Description,
            instance.ProjectName,
            references,
            hasLists: !instance._Value.Lists.IsDefaultOrEmpty);
    }
}