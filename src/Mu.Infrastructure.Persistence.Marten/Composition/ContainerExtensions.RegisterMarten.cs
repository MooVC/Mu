namespace Mu.Infrastructure.Persistence.Marten.Composition;

using System.Text.Json;
using System.Text.Json.Serialization;
using global::Marten;
using Light.GuardClauses;
using Mu.Modelling.State;
using Mu.Persistence.Composition;
using SimpleInjector;
using static Mu.Infrastructure.Persistence.Marten.Composition.ContainerExtensions_Resources;

/// <summary>
/// Registers Marten persistence with Simple Injector.
/// </summary>
public static class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Registers a write store that persists facts for <typeparamref name="TAggregate"/> in PostgreSQL through Marten.
        /// </summary>
        /// <typeparam name="TAggregate">The aggregate whose write store to register.</typeparam>
        /// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
        /// <param name="store">The caller-owned Marten document store configured for string stream keys.</param>
        /// <param name="category">A stable stream category unique to this aggregate type.</param>
        /// <param name="facts">A mapping from stable aliases to the concrete fact types this aggregate can replay.</param>
        /// <param name="conversion">An optional JSON converter that encodes equal identities as identical stream keys.</param>
        /// <param name="serialization">Optional JSON settings for fact payloads. These settings do not affect stream keys.</param>
        /// <returns>The container with the aggregate's write store registered.</returns>
        public Container RegisterMarten<TAggregate, TIdentity>(
            IDocumentStore store,
            string category,
            IReadOnlyDictionary<string, Type> facts,
            JsonConverter<TIdentity>? conversion = default,
            JsonSerializerOptions? serialization = default)
            where TAggregate : Aggregate, new()
            where TIdentity : struct
        {
            _ = container.MustNotBeNull(message: RegisterMartenContainerRequired);

            var stream = new Stream<TAggregate, TIdentity>(
                store,
                category,
                facts,
                conversion: conversion,
                serialization: serialization);

            return container.RegisterStream<TAggregate, TIdentity>(stream);
        }
    }
}