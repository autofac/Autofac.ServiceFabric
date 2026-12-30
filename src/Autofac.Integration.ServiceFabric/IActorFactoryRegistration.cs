// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Registers actor types with the Service Fabric runtime, so the runtime creates their actor services and actors from Autofac.
/// </summary>
/// <remarks>
/// <para>
/// This is registration with the Service Fabric runtime, through
/// <see cref="ActorRuntime.RegisterActorAsync{TActor}(Func{StatefulServiceContext, ActorTypeInformation, ActorService}, TimeSpan, CancellationToken)"/>,
/// which maps an actor type to an actor service factory. It is not an Autofac registration.
/// <see cref="AutofacActorExtensions.RegisterActor{TActor}"/> registers the actor type with Autofac, and
/// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> calls this once the container is built.
/// </para>
/// </remarks>
internal interface IActorFactoryRegistration
{
    /// <summary>
    /// Registers an actor service factory with the Service Fabric runtime that resolves <typeparamref name="TActor"/>
    /// from a new lifetime scope for each actor.
    /// </summary>
    /// <param name="lifetimeScope">
    /// The scope the actor service is resolved from and each actor's lifetime scope begins from, usually the container.
    /// </param>
    /// <param name="registration">
    /// The arguments passed to <see cref="AutofacActorExtensions.RegisterActor{TActor}"/>.
    /// </param>
    /// <param name="cancellationToken">
    /// The token that cancels registration with the Service Fabric runtime.
    /// </param>
    /// <typeparam name="TActor">
    /// The actor type, already registered with Autofac.
    /// </typeparam>
    /// <returns>
    /// A task that completes when the Service Fabric runtime has accepted the factory.
    /// </returns>
    Task RegisterActorFactoryAsync<TActor>(
        ILifetimeScope lifetimeScope,
        ActorRegistration registration,
        CancellationToken cancellationToken)
        where TActor : ActorBase;
}
