namespace Muify.Service
{
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using Microsoft.CodeAnalysis.CSharp;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Modelling;
    using static Muify.Service.GenerateWebApiServiceWhenFeatureVisited_Resources;

    /// <summary>
    /// Generates the Web API endpoint that dispatches a request to the feature service.
    /// </summary>
    internal sealed class GenerateWebApiServiceWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            if (feature._Value.Metadata.HasWebApiService || feature._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            Symbol context = (Name: "HttpContext", Qualifier: "Microsoft.AspNetCore.Http");
            Symbol extensions = (Name: "HttpContextExtensions", Qualifier: "Mu.Communications.Ipc.WebApi");
            Symbol guard = (Name: "Guard", Qualifier: "Ardalis.GuardClauses");
            Symbol ledger = (Name: "Ledger", Qualifier: "Mu.Communications.Tracing");
            Symbol manager = (Name: "IScopeManager", Qualifier: "Mu.Auditing");
            Symbol mediator = (Name: "IMediator", Qualifier: "Mu.Communications.Mediation");
            Symbol request = (feature._Value.Name, feature.Namespace);
            Symbol result = feature.GetResultSymbol();

            Symbol response = Symbol.Undefined
                .Named((Name: "Result", Qualifier: "Mu"))
                .WithArguments(result);

            Symbol scope = (Name: "Scope", Qualifier: "Mu.Auditing");
            Symbol scribe = (Name: "IScribe", Qualifier: "Mu.Communications.Tracing");

            Symbol task = Symbol.Undefined
                .Named((Name: "Task", Qualifier: "System.Threading.Tasks"))
                .WithArguments(response);

            Variable parameter = feature._Value.Name;

            Snippet body = Snippet
                .From(
                    Configuration.Options,
                    "return await mediator",
                    $"    .Execute<{request.ToSnippet(Configuration.Options)}, {result.ToSnippet(Configuration.Options)}>({parameter}, context.RequestAborted)",
                    "    .ConfigureAwait(false);")
                .Block(Configuration.Options, "using (scribe.Set(ledger))")
                .Block(Configuration.Options, $"using (manager.Begin({scope.ToSnippet(Configuration.Options)}.External))")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(Configuration.Options, $"{ledger.ToSnippet(Configuration.Options)} ledger = {extensions.ToSnippet(Configuration.Options)}.ToLedger(context, {parameter});")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(
                    Configuration.Options,
                    $"_ = {guard.ToSnippet(Configuration.Options)}.Against.Null({parameter}, message: {SymbolDisplay.FormatLiteral(ObserveRequestRequired, quote: true)});",
                    $"_ = {guard.ToSnippet(Configuration.Options)}.Against.Null(context, message: {SymbolDisplay.FormatLiteral(ObserveContextRequired, quote: true)});");

            Class service = Class.Undefined
                .Named("Service")
                .WithMethods(method => method
                    .Accepts((feature._Value.Name, Type: request))
                    .Accepts((Name: "Context", Type: context))
                    .Named(feature._Value.Name)
                    .Returns(task)
                    .WithBody(body))
                .WithParameters((Name: "Mediator", Type: mediator))
                .WithParameters((Name: "Manager", Type: manager))
                .WithParameters((Name: "Scribe", Type: scribe));

            string content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Containing(Class.Undefined
                        .Containing(service)
                        .IsStatic(true)
                        .Named("WebApi"))
                    .Named($"{feature._Value.Name}Service")
                    .WithExtensibility(Modifiers.Implicit)
                    .WithScope(Scopes.Unspecified))
                .From(feature.Namespace)
                .Referencing((Alias: string.Empty, Qualifier: "Ardalis.GuardClauses"))
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{feature.Namespace}.{feature._Value.Name}Service.WebApi.Service");
        }

        /// <summary>
        /// Builds the path shared by the Web API endpoint and its client.
        /// </summary>
        /// <param name="feature">The feature node with its unit and namespace context.</param>
        /// <returns>A slash-prefixed route containing the model, scope, area, unit and feature names.</returns>
        internal static string GetRoute(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            ImmutableArray<Name> nodes = ImmutableArray.Create(feature._Root.Name)
                .AddRange(feature._Root.Scope.ToImmutableArray())
                .Add(feature.Features.Unit.Units.Area._Value.Name)
                .Add(feature.Features.Unit._Value.Name)
                .Add(feature._Value.Name);

            return "/" + string.Join("/", nodes);
        }
    }
}