// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Defines a registration for a factory that can create an actor service.
/// </summary>
internal interface IActorFactoryRegistration
{
    /// <summary>
    /// Registers a factory for creating an actor service.
    /// </summary>
    /// <param name="lifetimeScope">
    /// The root lifetime scope / container serving as the parent from which
    /// the service lifetime will be created.
    /// </param>
    /// <param name="registration">The arguments passed when the actor was registered.</param>
    /// <param name="cancellationToken">The token that cancels registration with the runtime.</param>
    /// <typeparam name="TActor">The type of the actor to register.</typeparam>
    /// <returns>A task that completes when the runtime has registered the factory.</returns>
    Task RegisterActorFactoryAsync<TActor>(
        ILifetimeScope lifetimeScope,
        ActorRegistration registration,
        CancellationToken cancellationToken)
        where TActor : ActorBase;
}
