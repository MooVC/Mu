namespace Mu.Modelling.Components.ModelVisitorTests;

using System.Runtime.CompilerServices;
using Graphify;

public sealed partial class WhenObserveIsCalled
{
    private sealed class NodeVisitor<TNode> : IModelVisitor<TNode, TNode>
        where TNode : class, IGraph<Model>
    {
        public async IAsyncEnumerable<TNode> Observe(TNode instance, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return instance;
        }
    }
}