// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// The arguments passed to <see cref="AutofacActorExtensions.RegisterActor{TActor}"/>, kept until
/// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> registers the actor type with the Service Fabric runtime.
/// </summary>
/// <remarks>
/// <para>
/// This is not an Autofac registration. <see cref="AutofacActorExtensions.RegisterActor{TActor}"/> registers the
/// actor type with Autofac immediately; these arguments only configure the actor service that Service Fabric creates later.
/// </para>
/// </remarks>
internal sealed class ActorRegistration
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ActorRegistration"/> class.
    /// </summary>
    /// <param name="actorServiceType">
    /// The type of actor service to create.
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
    public ActorRegistration(
        Type actorServiceType,
        Func<ActorBase, IActorStateProvider, IActorStateManager>? stateManagerFactory,
        IActorStateProvider? stateProvider,
        ActorServiceSettings? settings,
        object? lifetimeScopeTag,
        Action<ContainerBuilder>? configurationAction)
    {
        ActorServiceType = actorServiceType;
        StateManagerFactory = stateManagerFactory;
        StateProvider = stateProvider;
        Settings = settings;
        LifetimeScopeTag = lifetimeScopeTag;
        ConfigurationAction = configurationAction;
    }

    /// <summary>
    /// Gets the type of actor service to create.
    /// </summary>
    public Type ActorServiceType
    {
        get;
    }

    /// <summary>
    /// Gets the factory that creates each actor's state manager.
    /// </summary>
    public Func<ActorBase, IActorStateProvider, IActorStateManager>? StateManagerFactory
    {
        get;
    }

    /// <summary>
    /// Gets the state provider for the actor service.
    /// </summary>
    public IActorStateProvider? StateProvider
    {
        get;
    }

    /// <summary>
    /// Gets the settings for the actor service.
    /// </summary>
    public ActorServiceSettings? Settings
    {
        get;
    }

    /// <summary>
    /// Gets the tag applied to each actor's lifetime scope.
    /// </summary>
    public object? LifetimeScopeTag
    {
        get;
    }

    /// <summary>
    /// Gets the callback invoked while configuring each actor's lifetime scope.
    /// </summary>
    public Action<ContainerBuilder>? ConfigurationAction
    {
        get;
    }
}
