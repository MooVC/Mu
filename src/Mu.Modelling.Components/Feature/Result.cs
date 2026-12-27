namespace Mu.Modelling.Components.Feature;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Light.GuardClauses;
using MooVC;
using MooVC.Modelling;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Components.Syntax.CSharp;
using Mu.Modelling.Syntax.CSharp;
using static Mu.Modelling.Components.Feature.Result_Resources;
using Builder = MooVC.Syntax.Builder;
using ResultModel = Mu.Modelling.Result;

/// <summary>
/// Generates the result type for a feature that declares an output.
/// </summary>
internal sealed class Result
    : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
{
    /// <inheritdoc />
    public async IAsyncEnumerable<File> Observe(
        Model.Graph.Areas.Area.Units.Unit.Features.Feature instance,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        ImmutableArray<ResultModel> results = instance._Value.Results;
        bool isCreational = instance._Value.Type.IsMutational && instance._Value.Mutational.Type.IsCreational;

        if (results.Length == 0 && instance._Value.Type.IsMutational)
        {
            yield break;
        }

        var content = Builder
            .New<Definition>()
            .For<Record>(record => record
                .Containing(Type
                    .New<Record>()
                    .Named(nameof(Result))
                    .ForkOn(_ => isCreational, @true: result => DefineIdentity(instance, result), @false: _ => _)
                    .WithParameters(results)
                    .WithParameterGuards())
                .Named(instance._Value.Name))
            .From(instance.Namespace)
            .ImportReferences(instance.Namespace)
            .ToSnippet(instance._Root.Options);

        yield return new File(content, Extensions.Code, $"{instance._Value.Name}.{nameof(Result)}", $"{Folders.Source}/{instance.ProjectName}/");
    }

    private static Record DefineIdentity(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature, Record record)
    {
        string description = $"The {nameof(feature.Features.Unit._Value.Identity)} of the Newly Created {feature.Features.Unit._Value.Name}";

        return record.WithParameters(identity => identity
            .AttributedWith(
                typeof(DescriptionAttribute),
                attribute => attribute.WithArguments((Name: string.Empty, Value: $"\"{description}\"")))
            .Named(nameof(feature.Features.Unit._Value.Identity))
            .OfType(feature.Features.Unit._Value.Identity.GetSymbol(feature.Namespace)));
    }
}