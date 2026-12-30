// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.ServiceFabric.Services.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Defines a registration for a factory that can create a stateful service.
/// </summary>
internal interface IStatefulServiceFactoryRegistration
{
    /// <summary>
    /// Registers a factory for creating a stateful service.
    /// </summary>
    /// <param name="lifetimeScope">
    /// The root lifetime scope / container serving as the parent from which
    /// the service lifetime will be created.
    /// </param>
    /// <param name="serviceTypeName">ServiceTypeName as provided in service manifest.</param>
    /// <param name="lifetimeScopeTag">The tag applied to the <see cref="ILifetimeScope"/> in which the stateful service is hosted.</param>
    /// <param name="configurationAction">
    /// Callback invoked after the global configuration action while configuring the lifetime scope for this registration.
    /// </param>
    /// <param name="cancellationToken">The token that cancels registration with the runtime.</param>
    /// <typeparam name="TService">The type of the stateful service to register.</typeparam>
    /// <returns>A task that completes when the runtime has registered the factory.</returns>
    Task RegisterStatefulServiceFactoryAsync<TService>(
        ILifetimeScope lifetimeScope,
        string serviceTypeName,
        object? lifetimeScopeTag,
        Action<ContainerBuilder>? configurationAction,
        CancellationToken cancellationToken)
        where TService : StatefulServiceBase;
}
