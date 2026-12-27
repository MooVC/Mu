namespace Muify
{
    using System.Collections.Generic;
    using MooVC.Syntax;

    /// <summary>
    /// Produces a source file for a Muify attribute during generator initialization.
    /// </summary>
    internal abstract class AttributeStrategy
        : IPostInitializationStrategy
    {
        private readonly string _hint;

        /// <summary>
        /// Initializes a new instance of the <see cref="AttributeStrategy"/> class.
        /// </summary>
        /// <param name="hint">The unique hint name for the generated source.</param>
        private protected AttributeStrategy(string hint)
        {
            _hint = hint;
        }

        /// <inheritdoc />
        public IEnumerable<File> Apply()
        {
            Snippet content = GetContent();

            yield return new File(content, _hint);
        }

        /// <summary>
        /// Builds the attribute declaration.
        /// </summary>
        /// <returns>The C# source to add under the configured hint name.</returns>
        protected abstract Snippet GetContent();
    }
}