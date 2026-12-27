namespace Muify.Semantics
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Light.GuardClauses;
    using Microsoft.CodeAnalysis;
    using Mu.Modelling;
    using static Muify.Semantics.ITypeSymbolExtensions_Resources;

    /// <content>
    /// Discovers components used by a unit.
    /// </content>
    internal static partial class ITypeSymbolExtensions
    {
        /// <summary>
        /// Classifies referenced domain types as entities or values.
        /// </summary>
        /// <param name="symbol">The unit definition whose properties reference the members.</param>
        /// <param name="components">The discovered entity components followed by value components.</param>
        /// <param name="lists">An empty array, reserved for list definitions.</param>
        /// <param name="cancellationToken">The token used to cancel member discovery.</param>
        public static void IdentifyMembers(this ITypeSymbol symbol, out Component[] components, out List[] lists, CancellationToken cancellationToken)
        {
            _ = symbol.MustNotBeNull(message: IdentifyMembersSymbolRequired);
            EnsureNotCanceled(cancellationToken);

            var entities = new List<Component>();
            var enumerations = new List<List>();
            var values = new List<Component>();

            foreach (ITypeSymbol type in symbol.GetReferencedTypes())
            {
                EnsureNotCanceled(cancellationToken);

                if (!(type is INamedTypeSymbol named && named.SpecialType == SpecialType.None))
                {
                    continue;
                }

                if (named.IsRecord)
                {
                    values.Add(named.CatalogValue());

                    continue;
                }

                if (!(named.TypeKind == TypeKind.Class || named.TypeKind == TypeKind.Struct))
                {
                    continue;
                }

                entities.Add(named.CatalogEntity());
            }

            components = entities
                .Concat(values)
                .ToArray();

            lists = enumerations.ToArray();
        }

        private static void EnsureNotCanceled(CancellationToken cancellationToken)
        {
            Check.InvalidArgument(
                cancellationToken.IsCancellationRequested,
                cancellationToken,
                token => new OperationCanceledException(IdentifyMembersCancellationTokenUncancelledRequired, token));
        }
    }
}