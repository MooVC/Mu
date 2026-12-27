namespace Mu.Modelling.Components.ModelVisitorTests;

using System.Runtime.CompilerServices;
using Graphify;
using Microsoft.Extensions.DependencyInjection;
using MooVC.Modelling;
using Mu.Modelling.Testing;
using AreaNode = Mu.Modelling.Model.Graph.Areas.Area;
using UnitNode = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit;

public sealed class WhenObserveIsCalled
{
    public static IEnumerable<(Type Visitor, Type Node, Func<bool, CancellationToken, Task> Observe)> Visitors()
    {
        yield return Visitor<UnitNode>(new Domain.Aggregate());
        yield return Visitor<UnitNode>(new Domain.Allocator());
        yield return Visitor<AreaNode.Components.Component>(new Domain.Entity());
        yield return Visitor<UnitNode.Components.Component>(new Domain.Entity());
        yield return Visitor<UnitNode.Identity>(new Domain.Identity());
        yield return Visitor<AreaNode.Lists.List>(new Domain.List());
        yield return Visitor<UnitNode.Lists.List>(new Domain.List());
        yield return Visitor<AreaNode>(new Domain.Project());
        yield return Visitor<UnitNode>(new Domain.Project());
        yield return Visitor<AreaNode.Components.Component>(new Domain.Value());
        yield return Visitor<UnitNode.Components.Component>(new Domain.Value());
        yield return Visitor<UnitNode.Features.Feature>(new Feature.Project());
        yield return Visitor<UnitNode.Features.Feature>(new Feature.Request());
        yield return Visitor<UnitNode.Features.Feature>(new Feature.Result());
        yield return Visitor<Model.Graph.Options>(new Mirror(Substitute.For<IHttpClientFactory>()));
        yield return Visitor<Model.Graph.Areas>(new Solution());
    }

    [Test]
    [MethodDataSource(nameof(Visitors))]
    public async Task GivenMissingNodeThenIdentifiesTheArgument(Type visitor, Type node, Func<bool, CancellationToken, Task> observe)
    {
        // Arrange
        const string expected = "instance";

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => observe(true, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(expected);
    }

    [Test]
    [MethodDataSource(nameof(Visitors))]
    public async Task GivenCancelledGenerationThenPropagatesTheToken(Type visitor, Type node, Func<bool, CancellationToken, Task> observe)
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => observe(false, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    private static (Type Visitor, Type Node, Func<bool, CancellationToken, Task> Observe) Visitor<TNode>(IModelVisitor<TNode, File> visitor)
        where TNode : class, IGraph<Model>
    {
        return (visitor.GetType(), typeof(TNode), Observe);

        async Task Observe(bool missing, CancellationToken cancellationToken)
        {
            TNode instance = missing ? default! : await GetNode<TNode>();

            // Only the visitor should see the cancelled token.
            _ = await visitor.Observe(instance, cancellationToken).ToArrayAsync(CancellationToken.None);
        }
    }

    private static async Task<TNode> GetNode<TNode>()
        where TNode : class, IGraph<Model>
    {
        Model model = TestData.Single.Model.Defines(area => area
            .Named("Sales")
            .Owns(component => component.Named("Vehicle"))
            .Sets(list => list.Named("Colours")));

        var services = new ServiceCollection();
        _ = services.AddSingleton<IModelVisitor<TNode, TNode>, NodeVisitor<TNode>>();
        _ = services.AddModelNavigator();
        using ServiceProvider provider = services.BuildServiceProvider();
        IModelNavigator navigator = provider.GetRequiredService<IModelNavigator>();

        return await navigator.Navigate<TNode>(model, CancellationToken.None).FirstAsync();
    }

    private sealed class NodeVisitor<TNode> : IModelVisitor<TNode, TNode>
        where TNode : class, IGraph<Model>
    {
        public async IAsyncEnumerable<TNode> Observe(TNode instance, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return instance;
        }
    }
}