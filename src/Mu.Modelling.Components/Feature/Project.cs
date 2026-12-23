namespace Mu.Modelling.Components.Feature;

using System.Runtime.CompilerServices;
using MooVC.Modelling;

internal sealed class Project
    : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
{
    public async IAsyncEnumerable<File> Observe(
        Model.Graph.Areas.Area.Units.Unit.Features.Feature instance,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return ProjectTemplate.Create(
            instance._Value.Description,
            instance.ProjectName,
            [instance.DomainName],
            executable: true);
    }
}