namespace Muify
{
    using Light.GuardClauses;
    using Valuify;
    using static Muify.File_Resources;

    /// <summary>
    /// Pairs generated C# source with its Roslyn hint name.
    /// </summary>
    [Valuify]
    internal sealed partial class File
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="File"/> class.
        /// </summary>
        /// <param name="content">The generated C# source.</param>
        /// <param name="hint">The unique name Roslyn uses to identify this source.</param>
        public File(string content, string hint)
        {
            Content = content.MustNotBeNull(message: ConstructorContentRequired);
            Hint = hint.MustNotBeNullOrWhiteSpace(message: ConstructorHintRequired);
        }

        /// <summary>
        /// Gets the C# source text.
        /// </summary>
        /// <value>The complete source to add to the compilation.</value>
        public string Content { get; private set; }

        /// <summary>
        /// Gets the hint name supplied to Roslyn.
        /// </summary>
        /// <value>The name that distinguishes this source from other generator outputs.</value>
        public string Hint { get; private set; }
    }
}