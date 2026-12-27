namespace Mu.Modelling.Components;

/// <summary>
/// Defines paths relative to the generated solution root.
/// </summary>
internal static class Folders
{
    /// <summary>
    /// The directory for analyzer rulesets.
    /// </summary>
    public const string Analyzers = "analyzers";

    /// <summary>
    /// The directory for shared build configuration.
    /// </summary>
    public const string Build = "build";

    /// <summary>
    /// The directory for project documentation.
    /// </summary>
    public const string Documentation = "docs";

    /// <summary>
    /// The directory for GitHub repository configuration.
    /// </summary>
    public const string GitHub = ".github";

    /// <summary>
    /// The directory for locally built packages.
    /// </summary>
    public const string Packages = "packages";

    /// <summary>
    /// The directory for automation scripts.
    /// </summary>
    public const string Scripts = "scripts";

    /// <summary>
    /// The directory that contains generated projects.
    /// </summary>
    public const string Source = "src";

    /// <summary>
    /// The directory for GitHub Actions workflow definitions.
    /// </summary>
    public const string Workflows = ".github/workflows";
}