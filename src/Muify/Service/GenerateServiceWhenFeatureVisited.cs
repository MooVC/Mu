namespace Muify.Service
{
    using System.Collections.Generic;
    using System.Threading;
    using Microsoft.CodeAnalysis.CSharp;
    using MooVC.Syntax;
    using MooVC.Syntax.CSharp;
    using Mu.Modelling;
    using Muify.Modelling;
    using static Muify.Service.GenerateServiceWhenFeatureVisited_Resources;

    /// <summary>
    /// Generates the local service that forwards feature requests to the mediator.
    /// </summary>
    internal sealed class GenerateServiceWhenFeatureVisited
        : IModelVisitor<Model.Graph.Areas.Area.Units.Unit.Features.Feature, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Areas.Area.Units.Unit.Features.Feature feature)
        {
            if (feature._Value.Metadata.HasService || feature._Value.Metadata.IsOutOfScope)
            {
                yield break;
            }

            Symbol request = (feature._Value.Name, feature.Namespace);
            Symbol result = feature.GetResultSymbol();

            Symbol response = Symbol.Undefined
                .Named((Name: "Result", Qualifier: "Mu"))
                .WithArguments(result);

            Symbol contract = ($"I{feature._Value.Name}Service", Qualifier.Unqualified);
            Symbol guard = (Name: "Guard", Qualifier: "Ardalis.GuardClauses");

            Symbol mediator = (Name: "IMediator", Qualifier: "Mu.Communications.Mediation");

            Symbol manager = (Name: "IScopeManager", Qualifier: "Mu.Auditing");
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
                    $"    .Execute<{request.ToSnippet(Configuration.Options)}, {result.ToSnippet(Configuration.Options)}>({parameter}, cancellationToken)",
                    "    .ConfigureAwait(false);")
                .Block(Configuration.Options, $"using (scribe.Next({parameter}, out _))")
                .Block(Configuration.Options, $"using (manager.Begin({scope.ToSnippet(Configuration.Options)}.Internal))")
                .Prepend(Configuration.Options, Snippet.Blank)
                .Prepend(
                    Configuration.Options,
                    $"_ = {guard.ToSnippet(Configuration.Options)}.Against.Null({parameter}, message: {SymbolDisplay.FormatLiteral(ObserveRequestRequired, quote: true)});");

            string content = Builder
                .New<Definition>()
                .For<Class>(@class => @class
                    .Implements(contract)
                    .Named($"{feature._Value.Name}Service")
                    .WithMethods(method => method
                        .Accepts((feature._Value.Name, Type: request))
                        .Accepts((Name: "CancellationToken", Type: typeof(CancellationToken)))
                        .Named(feature._Value.Name)
                        .Returns(task)
                        .WithBody(body))
                    .WithParameters((Name: "Mediator", Type: mediator))
                    .WithParameters((Name: "Manager", Type: manager))
                    .WithParameters((Name: "Scribe", Type: scribe)))
                .From(feature.Namespace)
                .Referencing((Alias: string.Empty, Qualifier: "Ardalis.GuardClauses"))
                .ToSnippet(Configuration.Options);

            yield return new File(content, $"{feature.Namespace}.{feature._Value.Name}Service");
        }
    }
}