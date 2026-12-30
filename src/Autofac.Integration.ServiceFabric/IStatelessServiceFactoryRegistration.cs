// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Registers stateless service types with the Service Fabric runtime, so the runtime creates their instances from Autofac.
/// </summary>
/// <remarks>
/// <para>
/// This is registration with the Service Fabric runtime, through
/// <see cref="ServiceRuntime.RegisterServiceAsync(string, Func{StatelessServiceContext, StatelessService}, TimeSpan, CancellationToken)"/>,
/// which maps a service type name from the service manifest to a factory. It is not an Autofac registration.
/// <see cref="AutofacServiceExtensions.RegisterStatelessService{TService}"/> registers the service type with Autofac, and
/// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> calls this once the container is built.
/// </para>
/// </remarks>
internal interface IStatelessServiceFactoryRegistration
{
    /// <summary>
    /// Registers a factory with the Service Fabric runtime that resolves <typeparamref name="TService"/> from a new
    /// lifetime scope for each service instance.
    /// </summary>
    /// <param name="lifetimeScope">
    /// The scope each service instance's lifetime scope begins from, usually the container.
    /// </param>
    /// <param name="serviceTypeName">
    /// The service type name from the service manifest.
    /// </param>
    /// <param name="lifetimeScopeTag">
    /// The tag applied to each service instance's lifetime scope.
    /// </param>
    /// <param name="configurationAction">
    /// The callback passed to <see cref="AutofacServiceExtensions.RegisterStatelessService{TService}"/>, which adds
    /// Autofac registrations to each service instance's lifetime scope.
    /// </param>
    /// <param name="cancellationToken">
    /// The token that cancels registration with the Service Fabric runtime.
    /// </param>
    /// <typeparam name="TService">
    /// The stateless service type, already registered with Autofac.
    /// </typeparam>
    /// <returns>
    /// A task that completes when the Service Fabric runtime has accepted the factory.
    /// </returns>
    Task RegisterStatelessServiceFactoryAsync<TService>(
        ILifetimeScope lifetimeScope,
        string serviceTypeName,
        object? lifetimeScopeTag,
        Action<ContainerBuilder>? configurationAction,
        CancellationToken cancellationToken)
        where TService : StatelessService;
}
