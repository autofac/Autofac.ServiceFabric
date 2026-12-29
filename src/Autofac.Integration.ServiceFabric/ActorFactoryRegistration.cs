// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Default implementation of <see cref="IActorFactoryRegistration"/>.
/// </summary>
// ReSharper disable once ClassNeverInstantiated.Global
[SuppressMessage("Microsoft.Performance", "CA1812", Justification = "Instantiated at runtime via dependency injection")]
internal sealed class ActorFactoryRegistration : IActorFactoryRegistration
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ActorFactoryRegistration"/> class.
    /// </summary>
    /// <param name="constructorExceptionCallback">
    /// Callback will be invoked if an exception is thrown during resolving. The
    /// lifetime scope created for the service is passed to the callback and is
    /// disposed once the callback completes.
    /// </param>
    /// <param name="configurationAction">Callback will be invoked while configuring the lifetime scope for a service.</param>
    // ReSharper disable once UnusedMember.Global
    public ActorFactoryRegistration(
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
    public void RegisterActorFactory<TActor>(
        ILifetimeScope lifetimeScope,
        Type actorServiceType,
        Func<ActorBase, IActorStateProvider, IActorStateManager>? stateManagerFactory = null,
        IActorStateProvider? stateProvider = null,
        ActorServiceSettings? settings = null,
        object? lifetimeScopeTag = null,
        Action<ContainerBuilder>? configurationAction = null)
        where TActor : ActorBase
    {
        ActorRuntime.RegisterActorAsync<TActor>(
            CreateActorServiceFactory<TActor>(lifetimeScope, actorServiceType, stateManagerFactory, stateProvider, settings, lifetimeScopeTag, configurationAction))
            .GetAwaiter()
            .GetResult();
    }

    /// <summary>
    /// Creates the factory the actor runtime calls for each actor service replica.
    /// </summary>
    /// <typeparam name="TActor">
    /// The type of actor the service hosts.
    /// </typeparam>
    /// <param name="lifetimeScope">
    /// The lifetime scope that resolves the actor service.
    /// </param>
    /// <param name="actorServiceType">
    /// The type of actor service to resolve.
    /// </param>
    /// <param name="stateManagerFactory">
    /// The factory that creates each actor's state manager.
    /// </param>
    /// <param name="stateProvider">
    /// The state provider for the actor service.
    /// </param>
    /// <param name="settings">
    /// The settings for the actor service.
    /// </param>
    /// <param name="lifetimeScopeTag">
    /// The tag applied to each actor's lifetime scope.
    /// </param>
    /// <param name="configurationAction">
    /// Callback invoked while configuring each actor's lifetime scope.
    /// </param>
    /// <returns>
    /// The actor service factory.
    /// </returns>
    [ExcludeFromCodeCoverage]
    internal Func<StatefulServiceContext, ActorTypeInformation, ActorService> CreateActorServiceFactory<TActor>(
        ILifetimeScope lifetimeScope,
        Type actorServiceType,
        Func<ActorBase, IActorStateProvider, IActorStateManager>? stateManagerFactory,
        IActorStateProvider? stateProvider,
        ActorServiceSettings? settings,
        object? lifetimeScopeTag,
        Action<ContainerBuilder>? configurationAction)
        where TActor : ActorBase
    {
        return (context, actorTypeInfo) =>
        {
            ActorBase ActorFactory(ActorService actorService, ActorId actorId)
            {
                var serviceScope = BeginActorScope(lifetimeScope, context, actorService, actorId, lifetimeScopeTag, configurationAction);

                return ServiceScopeResolver.ResolveOrDispose<TActor>(serviceScope, ConstructorExceptionCallback);
            }

            return (ActorService)lifetimeScope.Resolve(
                actorServiceType,
                new TypedParameter(typeof(StatefulServiceContext), context),
                new TypedParameter(typeof(ActorTypeInformation), actorTypeInfo),
                new TypedParameter(typeof(Func<ActorService, ActorId, ActorBase>), (Func<ActorService, ActorId, ActorBase>)ActorFactory),
                new TypedParameter(typeof(Func<ActorBase, IActorStateProvider, IActorStateManager>), stateManagerFactory),
                new TypedParameter(typeof(IActorStateProvider), stateProvider),
                new TypedParameter(typeof(ActorServiceSettings), settings));
        };
    }

    /// <summary>
    /// Begins the lifetime scope that hosts one actor instance.
    /// </summary>
    /// <param name="lifetimeScope">The parent of the new lifetime scope.</param>
    /// <param name="context">The context of the actor service.</param>
    /// <param name="actorService">The actor service hosting the actor.</param>
    /// <param name="actorId">The identity of the actor.</param>
    /// <param name="lifetimeScopeTag">The tag applied to the new lifetime scope.</param>
    /// <param name="configurationAction">Callback invoked after <see cref="ConfigurationAction"/>.</param>
    /// <returns>The new lifetime scope.</returns>
    internal ILifetimeScope BeginActorScope(
        ILifetimeScope lifetimeScope,
        StatefulServiceContext context,
        ActorService actorService,
        ActorId actorId,
        object? lifetimeScopeTag,
        Action<ContainerBuilder>? configurationAction)
    {
        var tag = lifetimeScopeTag ?? Constants.DefaultLifetimeScopeTag;
        return lifetimeScope.BeginLifetimeScope(tag, builder =>
        {
            builder.RegisterInstance(context)
                .As<StatefulServiceContext>()
                .As<ServiceContext>();
            builder.RegisterInstance(actorService)
                .As<ActorService>();
            builder.RegisterInstance(actorId)
                .As<ActorId>();

            ConfigurationAction(builder);
            configurationAction?.Invoke(builder);
        });
    }
}
