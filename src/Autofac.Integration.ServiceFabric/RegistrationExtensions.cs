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
    /// Registers the Autofac components the Service Fabric integration needs, with default options.
    /// </summary>
    /// <param name="builder">
    /// The container builder to register the services with.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="builder"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Registering a service or actor calls this for you, so calling it yourself is optional.
    /// </para>
    /// </remarks>
    public static void RegisterServiceFabricSupport(this ContainerBuilder builder)
    {
        builder.RegisterServiceFabricSupport(null);
    }

    /// <summary>
    /// Registers the Autofac components the Service Fabric integration needs.
    /// </summary>
    /// <param name="builder">
    /// The container builder to register the services with.
    /// </param>
    /// <param name="configure">
    /// Callback that sets the integration's options, or <see langword="null"/> to leave them unchanged.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="builder"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// <para>
    /// The method can be called more than once, before or after registering services and actors.
    /// Every <paramref name="configure"/> callback runs, in the order they were passed, against the
    /// same <see cref="ServiceFabricOptions"/> when the container is built.
    /// </para>
    /// </remarks>
    public static void RegisterServiceFabricSupport(
        this ContainerBuilder builder,
        Action<ServiceFabricOptions>? configure)
    {
        if (builder == null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        if (!builder.Properties.TryGetValue(MetadataKey, out var value) || value is not List<Action<ServiceFabricOptions>> configureActions)
        {
            configureActions = [];
            builder.Properties[MetadataKey] = configureActions;
            builder.AddInternalRegistrations(configureActions);
        }

        if (configure != null)
        {
            configureActions.Add(configure);
        }
    }

    /// <summary>
    /// Shares one instance of the component within each Service Fabric actor's lifetime scope.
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
    /// <returns>
    /// A registration builder allowing further configuration of the component.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="registration"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Use this for components that a replica's concurrently running actors must not share, such as a
    /// database context.
    /// </para>
    /// </remarks>
    public static IRegistrationBuilder<TLimit, TActivatorData, TStyle>
        InstancePerActor<TLimit, TActivatorData, TStyle>(
            this IRegistrationBuilder<TLimit, TActivatorData, TStyle> registration)
    {
        if (registration == null)
        {
            throw new ArgumentNullException(nameof(registration));
        }

        return registration.InstancePerMatchingLifetimeScope(Constants.ActorLifetimeScopeTag);
    }

    /// <summary>
    /// Shares one instance of the component within each Service Fabric service or actor service replica's lifetime scope.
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
    /// registered in the replica's scope. A replica's actors share the instance and may use it concurrently;
    /// use <see cref="InstancePerActor"/> for one instance per actor.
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
        List<Action<ServiceFabricOptions>> configureActions)
    {
        // Read on first resolve, during the container's build callbacks, so every
        // RegisterServiceFabricSupport call has been made by then.
        var options = new Lazy<ServiceFabricOptions>(() =>
        {
            var result = new ServiceFabricOptions();
            foreach (var configure in configureActions)
            {
                configure(result);
            }

            return result;
        });

        Action<ILifetimeScope, Exception> ExceptionCallback() => options.Value.OnConstructorException ?? ((_, _) => { });
        Action<ContainerBuilder> ConfigurationCallback() => options.Value.ConfigureScope ?? (_ => { });

        builder.RegisterType<ActorInterceptor>()
            .InstancePerLifetimeScope();

        builder.RegisterType<ActorServiceInterceptor>()
            .InstancePerLifetimeScope();

        builder.RegisterType<ServiceInterceptor>()
            .InstancePerLifetimeScope();

        builder.Register(_ => new ActorFactoryRegistration(ExceptionCallback(), ConfigurationCallback()))
            .As<IActorFactoryRegistration>()
            .SingleInstance();

        builder.Register(_ => new StatelessServiceFactoryRegistration(ExceptionCallback(), ConfigurationCallback()))
            .As<IStatelessServiceFactoryRegistration>()
            .SingleInstance();

        builder.Register(_ => new StatefulServiceFactoryRegistration(ExceptionCallback(), ConfigurationCallback()))
            .As<IStatefulServiceFactoryRegistration>()
            .SingleInstance();
    }
}
