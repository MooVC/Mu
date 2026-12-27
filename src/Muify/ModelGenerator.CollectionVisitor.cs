namespace Muify
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Graphify;
    using Light.GuardClauses;
    using Mu.Modelling;
    using static Muify.CollectionVisitor_Resources;

    /// <content>
    /// Combines the output of multiple visitors for a single model node.
    /// </content>
    public partial class ModelGenerator
    {
        private sealed class CollectionVisitor<T>
            : IModelVisitor<T, File>
            where T : class, IGraph<Model>
        {
            private readonly Type[] _visitors;

            public CollectionVisitor(params Type[] visitors)
            {
                _visitors = visitors.MustNotContainNull(message: ConstructorVisitorsRequired);
            }

            public IEnumerable<File> Observe(T instance)
            {
                _ = instance.MustNotBeNull(message: ObserveInstanceRequired);

                return _visitors
                    .Select(visitor => Activator.CreateInstance(visitor))
                    .Cast<IModelVisitor<T, File>>()
                    .SelectMany(visitor => visitor.Observe(instance));
            }
        }
    }
}