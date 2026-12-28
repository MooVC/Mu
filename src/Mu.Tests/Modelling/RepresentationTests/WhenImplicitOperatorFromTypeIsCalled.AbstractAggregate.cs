namespace Mu.Modelling.RepresentationTests;

public sealed partial class WhenImplicitOperatorFromTypeIsCalled
{
    private abstract record AbstractAggregate(int Value)
        : UnsealedAggregate;
}