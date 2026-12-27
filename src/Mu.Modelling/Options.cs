namespace Mu.Modelling
{
    using Fluentify;
    using Light.GuardClauses;
    using static Mu.Modelling.Options_Resources;
    using SyntaxOptions = MooVC.Syntax.CSharp.Options;

    /// <summary>
    /// Configures template retrieval and syntax generation for a model.
    /// </summary>
    [Fluentify]
    public sealed partial class Options
    {
        /// <summary>
        /// The default template and syntax settings.
        /// </summary>
        public static readonly Options Default = new Options();

        /// <summary>
        /// Gets the GitHub settings used to retrieve project templates.
        /// </summary>
        /// <value>The template source and API settings, initialized from the GitHub defaults.</value>
        public GithubOptions Github { get; internal set; } = GithubOptions.Default;

        /// <summary>
        /// Gets the settings used to render C# source.
        /// </summary>
        /// <value>The C# formatting and generation settings, initially the syntax library defaults.</value>
        public SyntaxOptions Syntax { get; internal set; } = SyntaxOptions.Default;

        /// <summary>
        /// Extracts the template repository settings.
        /// </summary>
        /// <param name="options">The model options to read.</param>
        /// <returns>The configured GitHub options.</returns>
        public static implicit operator GithubOptions(Options options)
        {
            _ = options.MustNotBeNull(message: ImplicitOptionsRequired);

            return options.Github;
        }

        /// <summary>
        /// Extracts the C# rendering settings.
        /// </summary>
        /// <param name="options">The model options to read.</param>
        /// <returns>The configured syntax options.</returns>
        public static implicit operator SyntaxOptions(Options options)
        {
            _ = options.MustNotBeNull(message: ImplicitOptionsRequired);

            return options.Syntax;
        }
    }
}