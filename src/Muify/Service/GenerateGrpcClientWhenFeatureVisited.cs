namespace Muify.Service
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using Light.GuardClauses;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Service.GenerateGrpcClientWhenFeatureVisited_Resources;

    /// <summary>
    /// Generates a client that invokes the feature over gRPC and forwards the tracing context.
    /// </summary>
    internal sealed class GenerateGrpcClientWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            if (feature._Value.Metadata.HasGrpcClient || feature._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            Symbol context = (Name: "CallContext", Qualifier: "ProtoBuf.Grpc");
            Symbol options = (Name: "CallOptions", Qualifier: "Grpc.Core");
            Symbol contract = ($"I{feature._Value.Name}Service", Qualifier.Unqualified);
            Symbol dateTime = (Name: "DateTime", Qualifier: "System");
            Symbol extensions = (Name: "CallContextExtensions", Qualifier: "Mu.Communications.Tracing");
            Symbol grpc = ($"I{feature._Value.Name}Service.IGrpc", Qualifier.Unqualified);
            Symbol ledger = (Name: "Ledger", Qualifier: "Mu.Communications.Tracing");
            Symbol metadata = (Name: "Metadata", Qualifier: "Grpc.Core");
            Symbol request = (feature._Value.Name, feature.Namespace);
            Symbol result = feature.GetResultSymbol();

            Symbol response = Symbol.Undefined
                .Named((Name: "Result", Qualifier: "Mu"))
                .WithArguments(result);

            Symbol scribe = (Name: "IScribe", Qualifier: "Mu.Communications.Tracing");

            Symbol task = Symbol.Undefined
                .Named((Name: "Task", Qualifier: "System.Threading.Tasks"))
                .WithArguments(response);

            Variable parameter = feature._Value.Name;
            string conflict = parameter.ToString() == "conflict" ? "exception" : "conflict";

            var body = Snippet.From(
                Configuration.Options,
                GuardClause.NotNull(parameter, ObserveRequestRequired),
                Snippet.Blank,
                $"using var scope = _scribe.Next({parameter}, out {ledger.ToSnippet(Configuration.Options)} ledger);",
                Snippet.Blank,
                $"var headers = new {metadata.ToSnippet(Configuration.Options)}",
                "{",
                $"    {{ {extensions.ToSnippet(Configuration.Options)}.CausationHeader, ledger.Causation.ToString(\"D\") }},",
                $"    {{ {extensions.ToSnippet(Configuration.Options)}.CorrelationHeader, ledger.Correlation.ToString(\"D\") }},",
                "};",
                Snippet.Blank,
                $"var callOptions = new {options.ToSnippet(Configuration.Options)}(",
                "    headers: headers,",
                $"    deadline: {dateTime.ToSnippet(Configuration.Options)}.UtcNow.Add(_timeout),",
                "    cancellationToken: cancellationToken);",
                Snippet.Blank,
                "try",
                "{",
                "    return await _client",
                $"        .{feature._Value.Name}({parameter}, new {context.ToSnippet(Configuration.Options)}(callOptions))",
                "        .ConfigureAwait(false);",
                "}",
                $"catch (global::Grpc.Core.RpcException {conflict}) when ({conflict}.StatusCode == global::Grpc.Core.StatusCode.AlreadyExists",
                $"    && {conflict}.Trailers.GetValue(global::Mu.Communications.Ipc.IdempotencyHeaders.Conflict) == {parameter}.Identity.ToString(\"D\"))",
                "{",
                $"    throw new global::Mu.Persistence.IdempotencyConflictException({parameter}.Identity);",
                "}");

            Class client = Class.Undefined
                .Implements(contract)
                .Named("Client")
                .WithMethods(method => method
                    .Accepts((feature._Value.Name, Type: request))
                    .Accepts((Name: "CancellationToken", Type: typeof(CancellationToken)))
                    .Named(feature._Value.Name)
                    .Returns(task)
                    .WithBody(body))
                .WithDependency("client", grpc, ObserveClientRequired)
                .WithDependency("scribe", scribe, ObserveScribeRequired)
                .WithDependency("timeout", typeof(TimeSpan), ObserveTimeoutPositive, nameof(Check.MustBePositive));

            string content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Containing(Class.Undefined
                        .Containing(client)
                        .IsStatic(true)
                        .Named("Grpc"))
                    .Named($"{feature._Value.Name}Service")
                    .WithExtensibility(Modifiers.Implicit)
                    .WithScope(Scopes.Unspecified))
                .From(feature.Namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{feature.Namespace}.{feature._Value.Name}Service.Grpc.Client");
        }
    }
}