namespace Mu.Modelling.RepresentationTests;

using System.Reflection;
using Mu.Testing;

public sealed partial class WhenImplicitOperatorFromTypeIsCalled
{
    private sealed class IncompleteType(string missing)
        : TypeDelegator(typeof(TestData.TestAggregate))
    {
        public override Assembly Assembly => missing == nameof(Assembly) ? default! : base.Assembly;

        public override string? FullName => missing == nameof(FullName) ? default : base.FullName;

        public override string? Namespace => missing == nameof(Namespace) ? default : base.Namespace;
    }
}