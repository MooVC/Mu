namespace Muify.Service
{
    using System.Collections.Generic;
    using System.Threading;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis.CSharp;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Modelling;
    using Muify.Syntax.CSharp;
    using static Muify.Service.GenerateWebApiClientWhenFeatureVisited_Resources;

    /// <summary>
    /// Generates an HTTP client for the feature’s Web API route.
    /// </summary>
    internal sealed class GenerateWebApiClientWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            _ = feature.MustNotBeNull(message: ObserveFeatureRequired);

            if (feature._Value.Metadata.HasWebApiClient || feature._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            Symbol contract = ($"I{feature._Value.Name}Service", Qualifier.Unqualified);
            Symbol extensions = (Name: "HttpClientExtensions", Qualifier: "Mu.Communications.Ipc.WebApi");
            Symbol httpClient = (Name: "HttpClient", Qualifier: "System.Net.Http");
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
            string route = SymbolDisplay.FormatLiteral(GenerateWebApiServiceWhenFeatureVisited.GetRoute(feature), quote: true);

            var body = Snippet.From(
                Configuration.Options,
                GuardClause.NotNull(parameter, ObserveRequestRequired),
                Snippet.Blank,
                $"return await {extensions.ToSnippet(Configuration.Options)}",
                $"    .ExecuteWebApi<{request.ToSnippet(Configuration.Options)}, {result.ToSnippet(Configuration.Options)}>(_client, {route}, {parameter}, _scribe, cancellationToken)",
                "    .ConfigureAwait(false);");

            Class client = Class.Undefined
                .Implements(contract)
                .Named("Client")
                .WithMethods(method => method
                    .Accepts((feature._Value.Name, Type: request))
                    .Accepts((Name: "CancellationToken", Type: typeof(CancellationToken)))
                    .Named(feature._Value.Name)
                    .Returns(task)
                    .WithBody(body))
                .WithDependency("client", httpClient, ObserveClientRequired)
                .WithDependency("scribe", scribe, ObserveScribeRequired);

            string content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Containing(Class.Undefined
                        .Containing(client)
                        .IsStatic(true)
                        .Named("WebApi"))
                    .Named($"{feature._Value.Name}Service")
                    .WithExtensibility(Modifiers.Implicit)
                    .WithScope(Scopes.Unspecified))
                .From(feature.Namespace)
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{feature.Namespace}.{feature._Value.Name}Service.WebApi.Client");
        }
    }
}