namespace Mu.Modelling.Components.Domain;

using System.Runtime.CompilerServices;
using Light.GuardClauses;
using MooVC;
using MooVC.Modelling;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Components.Syntax.CSharp;
using Mu.Modelling.Syntax.CSharp;
using static Mu.Modelling.Components.Domain.Aggregate_Resources;
using Builder = MooVC.Syntax.Builder;

/// <summary>
/// Generates the aggregate declaration for a model unit.
/// </summary>
internal sealed class Aggregate
    : IModelVisitor<Model.Graph.Areas.Area.Units.Unit, File>
{
    /// <inheritdoc />
    public async IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit instance, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        var content = Builder
            .New<Definition>()
            .For<Record>(record => record
                .AttributedWith(aggregate => aggregate
                    .Named(name => name
                        .Named((Name: "UnitAttribute", Qualifier: "Muify.Domain"))
                        .WithArguments(instance._Value.Identity.GetSymbol(instance.Namespace))))
                .DescribedAs(instance._Value.Description)
                .Named(instance._Value.Name)
                .Enumerate(
                    (attribute, current) => current.WithProperties(property => property.From(attribute)),
                    instance._Value.Attributes.OrderBy(attribute => attribute.Name)))
            .From(instance.Namespace)
            .ImportReferences(instance.Namespace)
            .ToSnippet(instance._Root.Options);

        yield return new File(content, Extensions.Code, instance._Value.Name, $"{Folders.Source}/{instance.ProjectName}/");
    }
}