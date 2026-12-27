namespace Muify.Serialization
{
    using System.Collections.Generic;
    using Light.GuardClauses;
    using Mu.Modelling;
    using Muify.Service;
    using static Muify.Serialization.GenerateBindersWhenSharedAssemblyVisited_Resources;

    /// <summary>
    /// Generates binders for eligible partial types in a shared assembly.
    /// </summary>
    internal sealed class GenerateBindersWhenSharedAssemblyVisited
        : IModelVisitor<Model.Graph.Metadata, File>
    {
        /// <inheritdoc />
        public IEnumerable<File> Observe(Model.Graph.Metadata metadata)
        {
            _ = metadata.MustNotBeNull(message: ObserveMetadataRequired);

            if (!metadata._Value.IsSharedProject)
            {
                yield break;
            }

            foreach (Poco type in metadata._Value.SharedTypes)
            {
                foreach (File binder in GenerateBinderWhenFeatureReferenceVisited.Generate(type))
                {
                    yield return binder;
                }
            }
        }
    }
}