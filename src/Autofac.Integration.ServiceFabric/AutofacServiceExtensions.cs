// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Builder;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Extension methods for registering services (stateful and stateless) with Autofac and Service Fabric.
/// </summary>
public static class AutofacServiceExtensions
{
    /// <summary>
    /// Registers a stateful service type with Autofac, so <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> can
    /// later register it with the Service Fabric runtime.
    /// </summary>
    /// <param name="builder">
    /// The container builder.
    /// </param>
    /// <param name="serviceTypeName">
    /// The service type name from the service manifest, which the Service Fabric runtime maps to this type.
    /// </param>
    /// <param name="lifetimeScopeTag">
    /// The tag applied to each service instance's lifetime scope.
    /// </param>
    /// <param name="configurationAction">
    /// Callback that adds Autofac registrations to each service instance's lifetime scope, after
    /// <see cref="ServiceFabricOptions.ConfigureScope"/>.
    /// </param>
    /// <typeparam name="TService">
    /// The type of the stateful service to register.
    /// </typeparam>
    /// <returns>
    /// A registration builder allowing further configuration of the component.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <typeparamref name="TService"/> is not a valid service type.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Building the container doesn't contact Service Fabric. The runtime only learns about the service type when
    /// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> runs, and from then on it creates each service
    /// instance by resolving it from a new lifetime scope. The service is wrapped in a dynamic proxy, so it must be
    /// public and not sealed.
    /// </para>
    /// </remarks>
    public static IRegistrationBuilder<TService, ConcreteReflectionActivatorData, SingleRegistrationStyle>
        RegisterStatefulService<TService>(
            this ContainerBuilder builder,
            string serviceTypeName,
            object? lifetimeScopeTag = null,
            Action<ContainerBuilder>? configurationAction = null)
        where TService : StatefulServiceBase
    {
        var registration = RegisterServiceWithContainer<TService>(builder, serviceTypeName, lifetimeScopeTag);

        builder.RegisterInstance(new RuntimeRegistration((scope, cancellationToken) =>
            scope.Resolve<IStatefulServiceFactoryRegistration>()
                .RegisterStatefulServiceFactoryAsync<TService>(scope, serviceTypeName, lifetimeScopeTag, configurationAction, cancellationToken)));

        return registration;
    }

    /// <summary>
    /// Registers a stateless service type with Autofac, so <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> can
    /// later register it with the Service Fabric runtime.
    /// </summary>
    /// <param name="builder">
    /// The container builder.
    /// </param>
    /// <param name="serviceTypeName">
    /// The service type name from the service manifest, which the Service Fabric runtime maps to this type.
    /// </param>
    /// <param name="lifetimeScopeTag">
    /// The tag applied to each service instance's lifetime scope.
    /// </param>
    /// <param name="configurationAction">
    /// Callback that adds Autofac registrations to each service instance's lifetime scope, after
    /// <see cref="ServiceFabricOptions.ConfigureScope"/>.
    /// </param>
    /// <typeparam name="TService">
    /// The type of the stateless service to register.
    /// </typeparam>
    /// <returns>
    /// A registration builder allowing further configuration of the component.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <typeparamref name="TService"/> is not a valid service type.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Building the container doesn't contact Service Fabric. The runtime only learns about the service type when
    /// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> runs, and from then on it creates each service
    /// instance by resolving it from a new lifetime scope. The service is wrapped in a dynamic proxy, so it must be
    /// public and not sealed.
    /// </para>
    /// </remarks>
    public static IRegistrationBuilder<TService, ConcreteReflectionActivatorData, SingleRegistrationStyle>
        RegisterStatelessService<TService>(
            this ContainerBuilder builder,
            string serviceTypeName,
            object? lifetimeScopeTag = null,
            Action<ContainerBuilder>? configurationAction = null)
        where TService : StatelessService
    {
        var registration = RegisterServiceWithContainer<TService>(builder, serviceTypeName, lifetimeScopeTag);

        builder.RegisterInstance(new RuntimeRegistration((scope, cancellationToken) =>
            scope.Resolve<IStatelessServiceFactoryRegistration>()
                .RegisterStatelessServiceFactoryAsync<TService>(scope, serviceTypeName, lifetimeScopeTag, configurationAction, cancellationToken)));

        return registration;
    }

    private static IRegistrationBuilder<TService, ConcreteReflectionActivatorData, SingleRegistrationStyle>
        RegisterServiceWithContainer<TService>(
            ContainerBuilder builder,
            string serviceTypeName,
            object? lifetimeScopeTag = null)
        where TService : class
    {
        if (builder == null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        if (string.IsNullOrEmpty(serviceTypeName))
        {
            throw new ArgumentException(AutofacServiceExtensionsResources.MissingServiceTypeNameErrorMessage, nameof(serviceTypeName));
        }

        var serviceType = typeof(TService);

        if (!serviceType.CanBeProxied())
        {
            throw new ArgumentException(serviceType.GetInvalidProxyTypeErrorMessage());
        }

        builder.RegisterServiceFabricSupport();

        var registration = builder.RegisterServiceWithInterception<TService, ServiceInterceptor>(lifetimeScopeTag);

        registration.EnsureRegistrationIsInstancePerLifetimeScope();

        return registration;
    }
}
