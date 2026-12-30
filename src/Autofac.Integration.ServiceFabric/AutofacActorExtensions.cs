// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Builder;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Extension methods for registering actors with Autofac and Service Fabric.
/// </summary>
public static class AutofacActorExtensions
{
    /// <summary>
    /// Registers an actor type with Autofac, so <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> can later
    /// register it with the Service Fabric runtime.
    /// </summary>
    /// <param name="builder">
    /// The container builder.
    /// </param>
    /// <param name="actorServiceType">
    /// The <see cref="ActorService"/> type Service Fabric hosts the actor in. Defaults to <see cref="ActorService"/>.
    /// </param>
    /// <param name="stateManagerFactory">
    /// A factory method to create <see cref="IActorStateManager"/>.
    /// </param>
    /// <param name="stateProvider">
    /// State provider to store the state for actor objects.
    /// </param>
    /// <param name="settings">
    /// Settings to configure the behavior of the actor service.
    /// </param>
    /// <param name="lifetimeScopeTag">
    /// The tag applied to each actor's lifetime scope.
    /// </param>
    /// <param name="configurationAction">
    /// Callback that adds Autofac registrations to each actor's lifetime scope, after
    /// <see cref="ServiceFabricOptions.ConfigureScope"/>.
    /// </param>
    /// <typeparam name="TActor">
    /// The type of the actor to register.
    /// </typeparam>
    /// <returns>
    /// A registration builder allowing further configuration of the component.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <typeparamref name="TActor"/> is not a valid actor type.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Building the container doesn't contact Service Fabric. The runtime only learns about the actor type when
    /// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> runs, and from then on it creates each actor by
    /// resolving it from a new lifetime scope. The actor is wrapped in a dynamic proxy, so it must be public and not
    /// sealed.
    /// </para>
    /// </remarks>
    public static IRegistrationBuilder<TActor, ConcreteReflectionActivatorData, SingleRegistrationStyle>
        RegisterActor<TActor>(
            this ContainerBuilder builder,
            Type? actorServiceType = null,
            Func<ActorBase, IActorStateProvider, IActorStateManager>? stateManagerFactory = null,
            IActorStateProvider? stateProvider = null,
            ActorServiceSettings? settings = null,
            object? lifetimeScopeTag = null,
            Action<ContainerBuilder>? configurationAction = null)
        where TActor : ActorBase
    {
        if (builder == null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        var actorType = typeof(TActor);

        if (!actorType.CanBeProxied())
        {
            throw new ArgumentException(actorType.GetInvalidProxyTypeErrorMessage());
        }

        if (actorServiceType == null)
        {
            actorServiceType = typeof(ActorService);
        }
        else
        {
            builder.RegisterType(actorServiceType).AsSelf().IfNotRegistered(actorServiceType);
        }

        if (!typeof(ActorService).IsAssignableFrom(actorServiceType))
        {
            throw new ArgumentException(actorServiceType.GetInvalidActorServiceTypeErrorMessage());
        }

        builder.RegisterServiceFabricSupport();

        var registration = builder.RegisterServiceWithInterception<TActor, ActorInterceptor>(lifetimeScopeTag);

        registration.EnsureRegistrationIsInstancePerLifetimeScope();

        var actorRegistration = new ActorRegistration(actorServiceType, stateManagerFactory, stateProvider, settings, lifetimeScopeTag, configurationAction);
        builder.RegisterInstance(new RuntimeRegistration((scope, cancellationToken) =>
            scope.Resolve<IActorFactoryRegistration>().RegisterActorFactoryAsync<TActor>(scope, actorRegistration, cancellationToken)));

        return registration;
    }
}
