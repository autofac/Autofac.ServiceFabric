// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Registers stateless service types with the Service Fabric runtime. See <see cref="IStatelessServiceFactoryRegistration"/>.
/// </summary>
// ReSharper disable once ClassNeverInstantiated.Global
[SuppressMessage("Microsoft.Performance", "CA1812", Justification = "Instantiated at runtime via dependency injection")]
internal sealed class StatelessServiceFactoryRegistration : IStatelessServiceFactoryRegistration
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StatelessServiceFactoryRegistration"/> class.
    /// </summary>
    /// <param name="constructorExceptionCallback">
    /// Callback will be invoked if an exception is thrown during resolving. The
    /// lifetime scope created for the service is passed to the callback and is
    /// disposed once the callback completes.
    /// </param>
    /// <param name="configurationAction">Callback will be invoked while configuring the lifetime scope for a service.</param>
    // ReSharper disable once UnusedMember.Global
    public StatelessServiceFactoryRegistration(
        Action<ILifetimeScope, Exception> constructorExceptionCallback,
        Action<ContainerBuilder> configurationAction)
    {
        ConstructorExceptionCallback = constructorExceptionCallback;
        ConfigurationAction = configurationAction;
    }

    /// <summary>
    /// Gets a callback that will be invoked if an exception is thrown during resolving.
    /// </summary>
    internal Action<ILifetimeScope, Exception> ConstructorExceptionCallback
    {
        get;
    }

    /// <summary>
    /// Gets a callback that will be invoked while configuring the lifetime scope for a service.
    /// </summary>
    internal Action<ContainerBuilder> ConfigurationAction
    {
        get;
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public Task RegisterStatelessServiceFactoryAsync<TService>(
        ILifetimeScope lifetimeScope,
        string serviceTypeName,
        object? lifetimeScopeTag,
        Action<ContainerBuilder>? configurationAction,
        CancellationToken cancellationToken)
        where TService : StatelessService
    {
        return ServiceRuntime.RegisterServiceAsync(
            serviceTypeName,
            context =>
            {
                var serviceScope = BeginServiceScope(lifetimeScope, context, lifetimeScopeTag, configurationAction);

                return ServiceScopeResolver.ResolveOrDispose<TService>(serviceScope, ConstructorExceptionCallback);
            },
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Begins the lifetime scope that hosts one instance of a stateless service.
    /// </summary>
    /// <param name="lifetimeScope">The parent of the new lifetime scope.</param>
    /// <param name="context">The context of the service instance.</param>
    /// <param name="lifetimeScopeTag">The tag applied to the new lifetime scope.</param>
    /// <param name="configurationAction">Callback invoked after <see cref="ConfigurationAction"/>.</param>
    /// <returns>The new lifetime scope.</returns>
    internal ILifetimeScope BeginServiceScope(
        ILifetimeScope lifetimeScope,
        StatelessServiceContext context,
        object? lifetimeScopeTag,
        Action<ContainerBuilder>? configurationAction)
    {
        var tag = lifetimeScopeTag ?? Constants.DefaultLifetimeScopeTag;
        return lifetimeScope.BeginLifetimeScope(tag, builder =>
        {
            builder.RegisterInstance(context)
                .As<StatelessServiceContext>()
                .As<ServiceContext>();

            ConfigurationAction(builder);
            configurationAction?.Invoke(builder);
        });
    }
}
