namespace Mu.Modelling.Components.Domain;

using System.Collections.Immutable;
using Light.GuardClauses;
using Monify;
using MooVC;
using MooVC.Modelling;
using MooVC.Syntax;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Components.Syntax.CSharp;
using Mu.Modelling.Syntax.CSharp;
using static Mu.Modelling.Components.Domain.List_Resources;
using Builder = MooVC.Syntax.Builder;
using Extensions = MooVC.Syntax.CSharp.Extensions;

/// <summary>
/// Generates a named list and its members for an area or unit.
/// </summary>
internal sealed class List
    : IModelVisitor<Model.Graph.Areas.Area.Lists.List, File>,
      IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Lists.List, File>
{
    /// <inheritdoc />
    public IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Lists.List instance, CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        return Create(
            instance._Value.Description,
            instance._Value.Name,
            instance.Namespace,
            instance._Value.Members,
            instance.ProjectName,
            instance._Root.Options);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Lists.List instance, CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        return Create(
            instance._Value.Description,
            instance._Value.Name,
            instance.Namespace,
            instance._Value.Members,
            instance.ProjectName,
            instance._Root.Options);
    }

    private static async IAsyncEnumerable<File> Create(
        Description description,
        Name name,
        Qualifier @namespace,
        ImmutableArray<Member> members,
        string project,
        Options options)
    {
        if (members.IsDefaultOrEmpty)
        {
            yield break;
        }

        var content = Builder
            .New<Definition>()
            .For<Struct>(@struct => @struct
                .AttributedWith(monify => monify.Named(
                    typeof(MonifyAttribute),
                    monify => monify.WithArguments(typeof(string))))
                .DescribedAs(description)
                .Enumerate(
                    (member, @struct) => @struct
                        .WithFields(field => field
                            .DescribedAs(member.Description)
                            .IsReadOnly(true)
                            .IsStatic(true)
                            .Named(member.Name)
                            .OfType((Name: name, Qualifier: @namespace))
                            .WithDefault($"$\"{{nameof({member.Name})}}\"")
                            .WithScope(Scopes.Public)),
                    members)
                .Named(name)
                .WithBehavior(Struct.Kinds.ReadOnly + Struct.Kinds.Record))
            .From(@namespace)
            .ImportReferences(@namespace)
            .ToSnippet(options);

        yield return new File(content, Extensions.Code, name, $"{Folders.Source}/{project}/");
    }
}