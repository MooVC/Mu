namespace Mu.Modelling.Components.Domain;

using System.Runtime.CompilerServices;
using System.Text.Json;
using Light.GuardClauses;
using MooVC.Modelling;
using MooVC.Syntax;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Syntax.CSharp;
using static Mu.Modelling.Components.Domain.Allocator_Resources;
using Builder = MooVC.Syntax.Builder;
using Extensions = MooVC.Syntax.CSharp.Extensions;

/// <summary>
/// Generates an identity allocator for units that cannot use the built-in GUID allocator.
/// </summary>
internal sealed class Allocator
    : IModelVisitor<Model.Graph.Areas.Area.Units.Unit, File>
{
    /// <inheritdoc />
    public async IAsyncEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit instance, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

        cancellationToken.ThrowIfCancellationRequested();

        if (instance._Value.Identity.IsType && instance._Value.Identity.Type == typeof(Guid))
        {
            yield break;
        }

        var content = Builder
            .New<Definition>()
            .For<Class>(@class => @class
                .Implements((Name: "IAllocator", Qualifier: "Mu.Modelling.Services"), @base => @base.WithArguments(instance._Value.Identity.GetSymbol(instance.Namespace)))
                .Named("Allocator")
                .WithMethods(allocate => DefineAllocate(allocate, instance))
                .WithMethods(confirm => DefineConfirm(confirm, instance))
                .WithMethods(surrender => DefineSurrender(surrender, instance)))
            .From(instance.Namespace)
            .ImportReferences(instance.Namespace)
            .ToSnippet(instance._Root.Options);

        yield return new File(content, Extensions.Code, "Allocator", $"{Folders.Source}/{instance.ProjectName}/");
    }

    private static Method DefineAllocate(Method allocate, Model.Graph.Areas.Area.Units.Unit unit)
    {
        return allocate
            .Accepts(useCase => useCase
                .Named("UseCase")
                .OfType((Name: "TUseCase", Qualifier: Qualifier.Unqualified)))
            .Accepts(cancellationToken => cancellationToken
                .Named("CancellationToken")
                .OfType(typeof(CancellationToken)))
            .Named("Allocate", declaration => declaration
                .WithArguments(useCase => useCase
                    .WithConstraints(constraint => constraint
                        .WithBase((Name: "UseCase", Qualifier: "Mu.Modelling.Behavior")))
                    .Named("TUseCase")))
            .Returns(result => result
                .OfType(typeof(ValueTask), task => task.WithArguments(unit._Value.Identity.GetSymbol(unit.Namespace)))
                .WithMode(Result.Modes.Synchronous))
            .WithBody(Snippet.From(
                $"_ = global::Light.GuardClauses.Check.MustNotBeNull(useCase, message: {JsonSerializer.Serialize(AllocateUseCaseRequired)});",
                string.Empty,
                "throw new NotImplementedException();"))
            .WithScope(Scopes.Public);
    }

    private static Method DefineConfirm(Method confirm, Model.Graph.Areas.Area.Units.Unit unit)
    {
        return confirm
            .Accepts(identity => identity
                .Named("Identity")
                .OfType(unit._Value.Identity.GetSymbol(unit.Namespace)))
            .Accepts(cancellationToken => cancellationToken
                .Named("CancellationToken")
                .OfType(typeof(CancellationToken)))
            .Named("Confirm")
            .Returns(typeof(ValueTask), result => result.WithMode(Result.Modes.Synchronous))
            .WithBody(Snippet.From(
                $"_ = global::Light.GuardClauses.Check.MustNotBeDefault(identity, message: {JsonSerializer.Serialize(ConfirmIdentityRequired)});",
                string.Empty,
                "return ValueTask.CompletedTask;"))
            .WithScope(Scopes.Public);
    }

    private static Method DefineSurrender(Method surrender, Model.Graph.Areas.Area.Units.Unit unit)
    {
        return surrender
            .Accepts(identity => identity
                .Named("Identity")
                .OfType(unit._Value.Identity.GetSymbol(unit.Namespace)))
            .Accepts(cancellationToken => cancellationToken
                .Named("CancellationToken")
                .OfType(typeof(CancellationToken)))
            .Named("Surrender")
            .Returns(typeof(ValueTask), result => result.WithMode(Result.Modes.Synchronous))
            .WithBody(Snippet.From(
                $"_ = global::Light.GuardClauses.Check.MustNotBeDefault(identity, message: {JsonSerializer.Serialize(SurrenderIdentityRequired)});",
                string.Empty,
                "return ValueTask.CompletedTask;"))
            .WithScope(Scopes.Public);
    }
}