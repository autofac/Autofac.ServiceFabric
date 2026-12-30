// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Registers actor types with the Service Fabric runtime. See <see cref="IActorFactoryRegistration"/>.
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
    [ExcludeFromCodeCoverage]
    public Task RegisterActorFactoryAsync<TActor>(
        ILifetimeScope lifetimeScope,
        ActorRegistration registration,
        CancellationToken cancellationToken)
        where TActor : ActorBase
    {
        return ActorRuntime.RegisterActorAsync<TActor>(
            CreateActorServiceFactory<TActor>(lifetimeScope, registration),
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Creates the factory the Service Fabric actor runtime calls for each actor service replica.
    /// </summary>
    /// <typeparam name="TActor">
    /// The type of actor the service hosts.
    /// </typeparam>
    /// <param name="lifetimeScope">
    /// The lifetime scope that resolves the actor service.
    /// </param>
    /// <param name="registration">
    /// The arguments passed to <see cref="AutofacActorExtensions.RegisterActor{TActor}"/>.
    /// </param>
    /// <returns>
    /// The actor service factory.
    /// </returns>
    [ExcludeFromCodeCoverage]
    internal Func<StatefulServiceContext, ActorTypeInformation, ActorService> CreateActorServiceFactory<TActor>(
        ILifetimeScope lifetimeScope,
        ActorRegistration registration)
        where TActor : ActorBase
    {
        return (context, actorTypeInfo) =>
        {
            var replicaScope = BeginReplicaScope(lifetimeScope, context, registration);

            ActorBase ActorFactory(ActorService actorService, ActorId actorId)
            {
                return replicaScope.CreateActor<TActor>(actorService, actorId, ConstructorExceptionCallback);
            }

            return ServiceScopeResolver.ResolveOrDispose(
                replicaScope.Scope,
                scope => scope.ResolveKeyed<ActorService>(
                    registration,
                    new TypedParameter(typeof(StatefulServiceContext), context),
                    new TypedParameter(typeof(ActorTypeInformation), actorTypeInfo),
                    new TypedParameter(typeof(Func<ActorService, ActorId, ActorBase>), (Func<ActorService, ActorId, ActorBase>)ActorFactory),
                    new TypedParameter(typeof(Func<ActorBase, IActorStateProvider, IActorStateManager>), registration.StateManagerFactory),
                    new TypedParameter(typeof(IActorStateProvider), registration.StateProvider),
                    new TypedParameter(typeof(ActorServiceSettings), registration.Settings)),
                ConstructorExceptionCallback);
        };
    }

    /// <summary>
    /// Begins the lifetime scope for one actor service replica.
    /// </summary>
    /// <param name="lifetimeScope">
    /// The parent of the new lifetime scope.
    /// </param>
    /// <param name="context">
    /// The context of the actor service replica.
    /// </param>
    /// <param name="registration">
    /// The arguments passed to <see cref="AutofacActorExtensions.RegisterActor{TActor}"/>.
    /// </param>
    /// <returns>
    /// The new replica scope.
    /// </returns>
    internal ActorReplicaScope BeginReplicaScope(
        ILifetimeScope lifetimeScope,
        StatefulServiceContext context,
        ActorRegistration registration)
    {
        var tag = registration.LifetimeScopeTag ?? Constants.DefaultLifetimeScopeTag;
        return new ActorReplicaScope(lifetimeScope, tag, builder =>
        {
            builder.RegisterInstance(context)
                .As<StatefulServiceContext>()
                .As<ServiceContext>();

            ConfigurationAction(builder);
            registration.ConfigurationAction?.Invoke(builder);
        });
    }
}
