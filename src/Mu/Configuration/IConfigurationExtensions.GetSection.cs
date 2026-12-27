namespace Mu.Configuration;

using Ardalis.GuardClauses;
using Microsoft.Extensions.Configuration;
using static Mu.Configuration.IConfigurationExtensions_Resources;

/// <summary>
/// Locates configuration sections using the names of Mu options types.
/// </summary>
public static partial class IConfigurationExtensions
{
    extension(IConfiguration configuration)
    {
        /// <summary>
        /// Gets the section named after the options type, excluding a trailing Options suffix.
        /// </summary>
        /// <typeparam name="TOptions">The options type.</typeparam>
        /// <returns>The configuration section for the options.</returns>
        public IConfigurationSection GetSection<TOptions>()
        {
            _ = Guard.Against.Null(configuration, message: GetSectionConfigurationRequired);

            const string suffix = nameof(Options);
            string name = typeof(TOptions).Name;
            int arity = name.IndexOf('`');

            if (arity >= 0)
            {
                name = name[..arity];
            }

            if (name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal))
            {
                name = name[..^suffix.Length];
            }

            return configuration.GetSection(name);
        }
    }
}