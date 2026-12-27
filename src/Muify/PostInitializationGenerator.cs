namespace Muify
{
    using System.Text;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.Text;
    using Muify.Domain;
    using Muify.Service;
    using static Muify.PostInitializationGenerator_Resources;

    /// <summary>
    /// Adds the embedded marker attributes Muify uses to recognize units, identities and feature requests.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class PostInitializationGenerator
        : IIncrementalGenerator
    {
        private static readonly IPostInitializationStrategy[] _strategies =
        {
            new CreationalAttributeStrategy(),
            new IdentityAttributeStrategy(),
            new NonMutationalStrategy(),
            new TransitionalAttributeStrategy(),
            new UnitAttributeStrategy(),
        };

        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            _ = context.MustNotBeDefault(message: InitializeContextRequired);

            context.RegisterPostInitializationOutput(Generate);
        }

        private static void Generate(IncrementalGeneratorPostInitializationContext context)
        {
            context.AddEmbeddedAttributeDefinition();

            foreach (IPostInitializationStrategy strategy in _strategies)
            {
                foreach (File file in strategy.Apply())
                {
                    context.AddSource(file.Hint, SourceText.From(file.Content, Encoding.UTF8));
                }
            }
        }
    }
}