namespace Mu.Modelling
{
    using System;
    using System.Diagnostics.CodeAnalysis;
    using System.Text.Json;
    using Light.GuardClauses;
    using static Mu.Modelling.GithubOptions_Resources;

    /// <content>Configures access to the template repository.</content>
    public sealed partial class Options
    {
        /// <summary>
        /// Specifies a GitHub repository and revision from which to retrieve templates.
        /// </summary>
        public sealed class GithubOptions
        {
            /// <summary>
            /// The public GitHub API and the master branch of Mu/Mu.Template, with no access token.
            /// </summary>
            [SuppressMessage("Critical Code Smell", "S3218:Inner class members should not shadow outer class \"static\" or type members", Justification = "Inner default is qualified.")]
            public static readonly GithubOptions Default = new GithubOptions(
                DefaultApiBaseAddress,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                },
                DefaultOwner,
                DefaultRepository,
                DefaultReference,
                string.Empty);

            private const string DefaultApiBaseAddress = "https://api.github.com/";
            private const string DefaultOwner = "Mu";
            private const string DefaultReference = "master";
            private const string DefaultRepository = "Mu.Template";

            /// <summary>
            /// Initializes a new instance of the <see cref="GithubOptions"/> class.
            /// </summary>
            /// <param name="apiBaseAddress">The base address of the GitHub API.</param>
            /// <param name="json">The JSON settings for API responses.</param>
            /// <param name="owner">The user or organization that owns the repository.</param>
            /// <param name="repository">The repository name.</param>
            /// <param name="reference">The branch, tag or commit to read.</param>
            /// <param name="token">The access token, or an empty string for anonymous access.</param>
            public GithubOptions(string apiBaseAddress, JsonSerializerOptions json, string owner, string repository, string reference, string token)
            {
                ApiBaseAddress = apiBaseAddress.MustBeUri(UriKind.Absolute, message: ConstructorApiBaseAddressRequired);
                Json = json.MustNotBeNull(message: ConstructorJsonRequired);
                Owner = owner.MustNotBeNull(message: ConstructorOwnerRequired);
                Repository = repository.MustNotBeNull(message: ConstructorRepositoryRequired);
                Reference = reference.MustNotBeNullOrWhiteSpace(message: ConstructorReferenceRequired);
                Token = token.MustNotBeNull(message: ConstructorTokenRequired);
            }

            /// <summary>
            /// Gets the base address of the GitHub API.
            /// </summary>
            /// <value>The API endpoint against which relative repository paths are resolved.</value>
            public string ApiBaseAddress { get; }

            /// <summary>
            /// Gets a value indicating whether both the owner and repository names are present.
            /// </summary>
            /// <value><see langword="true"/> when neither the owner nor the repository name is blank.</value>
            public bool IsConfigured => !string.IsNullOrWhiteSpace(Owner) && !string.IsNullOrWhiteSpace(Repository);

            /// <summary>
            /// Gets the JSON settings for reading API responses.
            /// </summary>
            /// <value>The serializer options used to read GitHub content metadata.</value>
            public JsonSerializerOptions Json { get; }

            /// <summary>
            /// Gets the user or organization that owns the repository.
            /// </summary>
            /// <value>The owner segment of the repository path.</value>
            public string Owner { get; }

            /// <summary>
            /// Gets the branch, tag or commit to read.
            /// </summary>
            /// <value>The revision passed in the ref query parameter.</value>
            public string Reference { get; }

            /// <summary>
            /// Gets the name of the template repository.
            /// </summary>
            /// <value>The repository segment of the contents API path.</value>
            public string Repository { get; }

            /// <summary>
            /// Gets the access token for GitHub API requests.
            /// </summary>
            /// <value>The GitHub credential, or an empty string for anonymous access.</value>
            public string Token { get; }

            /// <summary>
            /// Builds the GitHub contents API path for the configured revision.
            /// </summary>
            /// <param name="path">The repository-relative path, or a blank value for the repository root.</param>
            /// <returns>A relative API path including the revision query parameter.</returns>
            public string ContentsPath(string path)
            {
                _ = path.MustNotBeNull(message: ContentsPathPathRequired);

                if (string.IsNullOrWhiteSpace(path))
                {
                    return $"repos/{Owner}/{Repository}/contents?ref={Reference}";
                }

                return $"repos/{Owner}/{Repository}/contents/{path}?ref={Reference}";
            }
        }
    }
}