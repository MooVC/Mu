namespace Muify
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.Text;
    using Mu.Modelling;
    using Muify.Semantics;
    using static Muify.ModelGenerator_Resources;

    /// <summary>
    /// Generates C# source from the Mu model inferred from a project and its references.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed partial class ModelGenerator
        : IIncrementalGenerator
    {
        private static readonly IServiceProvider _provider = new ServiceProvider();

        /// <inheritdoc />
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            _ = context.MustNotBeDefault(message: InitializeContextRequired);

            IncrementalValueProvider<string> namespaces = context.AnalyzerConfigOptionsProvider.Select((provider, _) =>
                provider.GlobalOptions.TryGetValue("build_property.RootNamespace", out string rootNamespace) ? rootNamespace : string.Empty);

            IncrementalValueProvider<Model> models = context.CompilationProvider.Combine(namespaces)
                .Select((input, cancellationToken) => input.Left.ParseModel(input.Right, cancellationToken));

            context.RegisterSourceOutput(models, Generate);
        }

        private static void Generate(SourceProductionContext context, Model model)
        {
            var navigator = new ModelNavigator(_provider);
            IEnumerable<File> results = navigator.Navigate<File>(model);

            foreach (File result in results)
            {
                var source = SourceText.From(result.Content, Encoding.UTF8);

                context.AddSource($"{result.Hint}.g.cs", source);
            }
        }
    }
}