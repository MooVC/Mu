namespace Mu.Modelling.Components.Domain;

using System.Collections.Immutable;
using Light.GuardClauses;
using MooVC.Modelling;
using MooVC.Syntax;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Components.Syntax.CSharp;
using Mu.Modelling.Syntax.CSharp;
using static Mu.Modelling.Components.Domain.Value_Resources;
using Attribute = Mu.Modelling.Attribute;
using Builder = MooVC.Syntax.Builder;
using Extensions = MooVC.Syntax.CSharp.Extensions;

/// <summary>
/// Emits a value object declaration for a component defined on an area or unit.
/// </summary>
internal sealed class Value
    : IModelVisitor<Model.Graph.Areas.Area.Components.Component, File>,
      IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Components.Component, File>
{
    /// <inheritdoc />
    public IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Components.Component instance, CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        return Create(
            instance._Value.Description,
            instance._Value.Identifier,
            instance._Value.Name,
            instance.Namespace,
            instance.ProjectName,
            instance._Value.Attributes,
            instance._Root.Options);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Components.Component instance, CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        return Create(
            instance._Value.Description,
            instance._Value.Identifier,
            instance._Value.Name,
            instance.Namespace,
            instance.ProjectName,
            instance._Value.Attributes,
            instance._Root.Options);
    }

    private static async IAsyncEnumerable<File> Create(
        Description description,
        Attribute identifier,
        Name name,
        Qualifier @namespace,
        string project,
        ImmutableArray<Attribute> properties,
        Options options)
    {
        if (!identifier.IsUndefined)
        {
            yield break;
        }

        var content = Builder
            .New<Definition>()
            .For<Record>(record => record
                .DescribedAs(description)
                .Named(name)
                .WithParameters(properties)
                .WithParameterGuards())
            .From(@namespace)
            .ImportReferences(@namespace)
            .ToSnippet(options);

        yield return new File(content, Extensions.Code, name, $"{Folders.Source}/{project}/");
    }
}