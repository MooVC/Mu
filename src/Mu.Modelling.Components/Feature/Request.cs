namespace Mu.Modelling.Components.Feature;

using System.Runtime.CompilerServices;
using Light.GuardClauses;
using MooVC;
using MooVC.Modelling;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Syntax.CSharp;
using static Mu.Modelling.Components.Feature.Request_Resources;
using Builder = MooVC.Syntax.Builder;

/// <summary>
/// Generates the request type for a feature from its modelled inputs.
/// </summary>
internal sealed class Request
    : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
{
    /// <inheritdoc />
    public async IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature instance, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        Mutational mutation = instance._Value.Mutational;
        string attributeName = mutation.Type.IsCreational ? "CreationalAttribute" : "TransitionalAttribute";

        var content = Builder
            .New<Definition>()
            .For<Record>(record => record
                .DescribedAs(instance._Value.Description)
                .ForkOn(
                    _ => instance._Value.Type.IsMutational,
                    @true: record => record.AttributedWith(attribute => attribute
                        .Named(name => name
                            .Named((Name: attributeName, Qualifier: "Muify.Service"))
                            .WithArguments((Name: mutation.Fact, Qualifier: instance.Namespace)))),
                    @false: record => record.AttributedWith(attribute => attribute
                        .Named((Name: "NonMutationalAttribute", Qualifier: "Muify.Service"))))
                .Named(instance._Value.Name)
                .WithProperties(instance._Value.Parameters))
            .From(instance.Namespace)
            .ImportReferences(instance.Namespace)
            .ToSnippet(instance._Root.Options);

        yield return new File(content, Extensions.Code, instance._Value.Name, $"{Folders.Source}/{instance.ProjectName}/");
    }
}