// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Builder;
using Autofac.Core;
using Autofac.Core.Lifetime;
using Autofac.Extras.DynamicProxy;
using Castle.DynamicProxy;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Adds registration syntax to the <see cref="ContainerBuilder"/> type.
/// </summary>
public static class RegistrationExtensions
{
    private const string MetadataKey = "__ServiceFabricRegistered";

    /// <summary>
    /// Adds the core services required by the Service Fabric integration.
    /// </summary>
    /// <param name="builder">The container builder to register the services with.</param>
    /// <param name="constructorExceptionCallback">
    /// Callback will be invoked if an exception is thrown during resolving. The
    /// <see cref="ILifetimeScope"/> that was created for the service is passed to the
    /// callback so dependencies (a logger, for example) can be resolved from it. The
    /// scope is disposed after the callback completes.
    /// </param>
    /// <param name="configurationAction">Callback will be invoked while configuring the lifetime scope for a service.</param>
    public static void RegisterServiceFabricSupport(
        this ContainerBuilder builder,
        Action<ILifetimeScope, Exception>? constructorExceptionCallback = null,
        Action<ContainerBuilder>? configurationAction = null)
    {
        if (builder == null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        if (builder.Properties.ContainsKey(MetadataKey))
        {
            return;
        }

        builder.AddInternalRegistrations(constructorExceptionCallback, configurationAction);

        builder.Properties.Add(MetadataKey, true);
    }

    /// <summary>
    /// Shares one instance of the component within each Service Fabric service or actor lifetime scope.
    /// </summary>
    /// <typeparam name="TLimit">
    /// Registration limit type.
    /// </typeparam>
    /// <typeparam name="TActivatorData">
    /// Activator data type.
    /// </typeparam>
    /// <typeparam name="TStyle">
    /// Registration style.
    /// </typeparam>
    /// <param name="registration">
    /// The registration to configure.
    /// </param>
    /// <param name="lifetimeScopeTags">
    /// Additional tags to match, such as a <c>lifetimeScopeTag</c> passed when registering a service or actor.
    /// </param>
    /// <returns>
    /// A registration builder allowing further configuration of the component.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="registration"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Use this for components that depend on <see cref="System.Fabric.ServiceContext"/>, which is only
    /// registered in the service or actor scope. Each actor currently gets its own scope, but don't
    /// rely on actors not sharing instances: a future major version shares them within each replica.
    /// </para>
    /// </remarks>
    public static IRegistrationBuilder<TLimit, TActivatorData, TStyle>
        InstancePerServiceContext<TLimit, TActivatorData, TStyle>(
            this IRegistrationBuilder<TLimit, TActivatorData, TStyle> registration,
            params object[] lifetimeScopeTags)
    {
        if (registration == null)
        {
            throw new ArgumentNullException(nameof(registration));
        }

        var tags = new object[] { Constants.DefaultLifetimeScopeTag }.Concat(lifetimeScopeTags).ToArray();
        return registration.InstancePerMatchingLifetimeScope(tags);
    }

    /// <summary>
    /// Registers a service with class interception enabled, scoped to the service root lifetime.
    /// </summary>
    /// <param name="builder">The container builder to register the services with.</param>
    /// <param name="lifetimeScopeTag">The tag applied to the <see cref="ILifetimeScope"/> in which the actor service is hosted.</param>
    /// <typeparam name="TService">The type of service to register.</typeparam>
    /// <typeparam name="TInterceptor">The type of interceptor to use on the service.</typeparam>
    /// <returns>The registration for continued configuration.</returns>
    internal static IRegistrationBuilder<TService, ConcreteReflectionActivatorData, SingleRegistrationStyle>
        RegisterServiceWithInterception<TService, TInterceptor>(
            this ContainerBuilder builder,
            object? lifetimeScopeTag = null)
        where TService : class
        where TInterceptor : IInterceptor
    {
        return builder.RegisterType<TService>()
            .InstancePerMatchingLifetimeScope(lifetimeScopeTag ?? Constants.DefaultLifetimeScopeTag)
            .EnableClassInterceptors()
            .InterceptedBy(typeof(TInterceptor));
    }

    /// <summary>
    /// Adds a registration handler to ensure a registration is instance per matching lifetime scope.
    /// </summary>
    /// <param name="builder">The container builder to register the handler with.</param>
    /// <typeparam name="TService">The type of service to check.</typeparam>
    /// <returns>The registration for continued configuration.</returns>
    internal static IRegistrationBuilder<TService, ConcreteReflectionActivatorData, SingleRegistrationStyle>
        EnsureRegistrationIsInstancePerLifetimeScope<TService>(
            this IRegistrationBuilder<TService, ConcreteReflectionActivatorData, SingleRegistrationStyle> builder)
        where TService : class
    {
        return builder.OnRegistered(args =>
        {
            var registration = args.ComponentRegistration;

            if (registration.Lifetime.GetType() == typeof(MatchingScopeLifetime) &&
                registration.Sharing == InstanceSharing.Shared &&
                registration.Ownership == InstanceOwnership.OwnedByLifetimeScope)
            {
                return;
            }

            var message = typeof(TService).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage();
            throw new InvalidOperationException(message);
        });
    }

    private static void AddInternalRegistrations(
        this ContainerBuilder builder,
        Action<ILifetimeScope, Exception>? constructorExceptionCallback = null,
        Action<ContainerBuilder>? configurationAction = null)
    {
        var exceptionCallback = constructorExceptionCallback ?? ((_, _) => { });
        var configurationCallback = configurationAction ?? (_ => { });

        builder.RegisterType<ActorInterceptor>()
            .InstancePerLifetimeScope();

        builder.RegisterType<ServiceInterceptor>()
            .InstancePerLifetimeScope();

        builder.RegisterType<ActorFactoryRegistration>()
            .As<IActorFactoryRegistration>()
            .WithParameter(TypedParameter.From(exceptionCallback))
            .WithParameter(TypedParameter.From(configurationCallback))
            .SingleInstance();

        builder.RegisterType<StatelessServiceFactoryRegistration>()
            .As<IStatelessServiceFactoryRegistration>()
            .WithParameter(TypedParameter.From(exceptionCallback))
            .WithParameter(TypedParameter.From(configurationCallback))
            .SingleInstance();

        builder.RegisterType<StatefulServiceFactoryRegistration>()
            .As<IStatefulServiceFactoryRegistration>()
            .WithParameter(TypedParameter.From(exceptionCallback))
            .WithParameter(TypedParameter.From(configurationCallback))
            .SingleInstance();

        builder.RegisterType<ActorService>()
            .AsSelf()
            .InstancePerDependency();
    }
}
