namespace Mu.Modelling.Components.Domain;

using System.Runtime.CompilerServices;
using Light.GuardClauses;
using MooVC.Modelling;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Components.Syntax.CSharp;
using Mu.Modelling.Syntax.CSharp;
using static Mu.Modelling.Components.Domain.Identity_Resources;
using Builder = MooVC.Syntax.Builder;
using Extensions = MooVC.Syntax.CSharp.Extensions;

/// <summary>
/// Emits the identifier struct when the unit defines its identity as a component.
/// </summary>
internal sealed class Identity
    : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Identity, File>
{
    /// <inheritdoc />
    public async IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Identity instance, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        if (!instance._Value.IsComponent)
        {
            yield break;
        }

        var content = Builder
            .New<Definition>()
            .For<Struct>(@struct => @struct
                .DescribedAs(instance._Value.Component.Description)
                .Named(instance._Value.Component.Name)
                .WithBehavior(Struct.Kinds.ReadOnly + Struct.Kinds.Record)
                .WithProperties(instance._Value.Component.Attributes))
            .From(instance.Unit.Namespace)
            .ImportReferences(instance.Unit.Namespace)
            .ToSnippet(instance.Unit._Root.Options);

        yield return new File(content, Extensions.Code, instance._Value.Component.Name, $"{Folders.Source}/{instance.Unit.ProjectName}/");
    }
}