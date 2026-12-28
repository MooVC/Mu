namespace Mu.Modelling.RepresentationTests;

using System.Reflection;
using Mu.Testing;

public sealed partial class WhenImplicitOperatorToTypeIsCalled
{
    private sealed class UnresolvableType()
        : TypeDelegator(typeof(TestData.TestAggregate))
    {
        public override string FullName => $"{base.FullName}Missing";
    }
}