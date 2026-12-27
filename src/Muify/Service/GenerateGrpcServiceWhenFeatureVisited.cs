namespace Muify.Service
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Service.GenerateGrpcServiceWhenFeatureVisited_Resources;

    /// <summary>
    /// Generates the gRPC endpoint that dispatches a request to the feature service.
    /// </summary>
    internal sealed class GenerateGrpcServiceWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            if (feature._Value.Metadata.HasGrpcService || feature._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            Symbol contract = ($"I{feature._Value.Name}Service.IGrpc", Qualifier.Unqualified);
            Symbol extensions = (Name: "CallContextExtensions", Qualifier: "Mu.Communications.Tracing");
            Symbol ledger = (Name: "Ledger", Qualifier: "Mu.Communications.Tracing");
            Symbol manager = (Name: "IScopeManager", Qualifier: "Mu.Auditing");
            Symbol request = (feature._Value.Name, feature.Namespace);
            Symbol result = feature.GetResultSymbol();

            Symbol response = Symbol.Undefined
                .Named((Name: "Result", Qualifier: "Mu"))
                .WithArguments(result);

            Symbol scope = (Name: "Scope", Qualifier: "Mu.Auditing");
            Symbol scribe = (Name: "IScribe", Qualifier: "Mu.Communications.Tracing");

            Symbol mediator = (Name: "IMediator", Qualifier: "Mu.Communications.Mediation");

            Symbol task = Symbol.Undefined
                .Named((Name: "ValueTask", Qualifier: "System.Threading.Tasks"))
                .WithArguments(response);

            Variable parameter = feature._Value.Name;

            Snippet body = Snippet
                .From(
                    Configuration.Options,
                    "return await _mediator",
                    $"    .Execute<{request.ToSnippet(Configuration.Options)}, {result.ToSnippet(Configuration.Options)}>({parameter}, context.CancellationToken)",
                    "    .ConfigureAwait(false);")
                .Block(Configuration.Options, "using (_scribe.Set(ledger))")
                .Block(Configuration.Options, $"using (_manager.Begin({scope.ToSnippet(Configuration.Options)}.External))")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(Configuration.Options, $"{ledger.ToSnippet(Configuration.Options)} ledger = {extensions.ToSnippet(Configuration.Options)}.ToLedger(context, {parameter});")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(Configuration.Options, GuardClause.NotNull(parameter, ObserveRequestRequired));

            Class service = Class.Undefined
                .Implements(contract)
                .Named("Service")
                .WithMethods(method => method
                    .Accepts((feature._Value.Name, Type: request))
                    .Accepts(context => context
                        .DefaultedTo("default")
                        .Named("Context")
                        .OfType((Name: "CallContext", Qualifier: "ProtoBuf.Grpc")))
                    .Named(feature._Value.Name)
                    .Returns(task)
                    .WithBody(body))
                .WithDependency("mediator", mediator, ObserveMediatorRequired)
                .WithDependency("manager", manager, ObserveManagerRequired)
                .WithDependency("scribe", scribe, ObserveScribeRequired);

            string content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Containing(Class.Undefined
                        .Containing(service)
                        .IsStatic(true)
                        .Named("Grpc"))
                    .Named($"{feature._Value.Name}Service")
                    .WithExtensibility(Modifiers.Implicit)
                    .WithScope(Scopes.Unspecified))
                .From(feature.Namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{feature.Namespace}.{feature._Value.Name}Service.Grpc.Service");
        }
    }
}