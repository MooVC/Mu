namespace Muify
{
    using System.Collections.Generic;

    /// <summary>
    /// Supplies source files before the generator inspects the compilation.
    /// </summary>
    internal interface IPostInitializationStrategy
    {
        /// <summary>
        /// Builds the sources for this initialization step.
        /// </summary>
        /// <returns>The files to add to the compilation.</returns>
        IEnumerable<File> Apply();
    }
}