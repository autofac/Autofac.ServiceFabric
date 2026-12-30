// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Autofac.Core;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class ActorFactoryRegistrationTests
{
    public interface ITestActor : IActor
    {
    }

    [Fact]
    public void BeginReplicaScope_ConfigurationAction()
    {
        var invocations = new List<string>();
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invocations.Add("global"));
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var context = ActorTestFactory.CreateContext();
        var registration = new ActorRegistration(null, null, null, null, b =>
        {
            invocations.Add("registration");
            b.RegisterInstance("registered");
        });

        var replica = factoryRegistration.BeginReplicaScope(container, context, registration);

        Assert.Equal(["global", "registration"], invocations);
        Assert.Equal("registered", replica.Scope.Resolve<string>());
        Assert.Same(context, replica.Scope.Resolve<ServiceContext>());
        Assert.Same(context, replica.Scope.Resolve<StatefulServiceContext>());
    }

    [Fact]
    public void BeginReplicaScope_LifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var context = ActorTestFactory.CreateContext();

        var tagged = factoryRegistration.BeginReplicaScope(container, context, new ActorRegistration(null, null, null, "custom", null));
        var untagged = factoryRegistration.BeginReplicaScope(container, context, new ActorRegistration(null, null, null, null, null));

        Assert.Equal("custom", tagged.Scope.Tag);
        Assert.Equal("ServiceFabric", untagged.Scope.Tag);
    }

    [Fact]
    public void BeginReplicaScope_NullConfigurationAction()
    {
        var invocations = new List<string>();
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invocations.Add("global"));
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();

        factoryRegistration.BeginReplicaScope(container, ActorTestFactory.CreateContext(), new ActorRegistration(null, null, null, null, null));

        Assert.Equal(["global"], invocations);
    }

    // Issue #85: a custom actor service is resolved from the replica scope, so it
    // can depend on components that need the service context.
    [Fact]
    public void CreateActorServiceFactory_ActorServiceDependsOnReplicaScope()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<ReplicaDependency>().InstancePerServiceContext();
        builder.RegisterActor<TestActor>(typeof(DependentActorService));
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var context = ActorTestFactory.CreateContext();

        var factory = factoryRegistration.CreateActorServiceFactory<TestActor>(container, RegisteredActorRegistration(container));
        var actorService = (DependentActorService)factory(context, ActorTypeInformation.Get(typeof(TestActor)));

        Assert.Same(context, actorService.Dependency.Context);
    }

    [Fact]
    public void CreateActorServiceFactory_ResolveFails()
    {
        var builder = new ContainerBuilder();
        ILifetimeScope? callbackScope = null;
        builder.RegisterServiceFabricSupport(options => options.OnConstructorException = (scope, _) => callbackScope = scope);
        builder.RegisterActor<TestActor>(typeof(DependentActorService));
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var factory = factoryRegistration.CreateActorServiceFactory<TestActor>(container, RegisteredActorRegistration(container));

        Assert.Throws<DependencyResolutionException>(() => factory(ActorTestFactory.CreateContext(), ActorTypeInformation.Get(typeof(TestActor))));

        Assert.NotNull(callbackScope);
        Assert.Throws<ObjectDisposedException>(() => callbackScope.Resolve<ServiceContext>());
    }

    [Fact]
    public void CreateActorServiceFactory_StateProvider()
    {
        var builder = new ContainerBuilder();
        var stateProvider = Substitute.For<IActorStateProvider>();
        builder.RegisterActor<TestActor>(stateProvider: stateProvider);
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();

        var factory = factoryRegistration.CreateActorServiceFactory<TestActor>(container, RegisteredActorRegistration(container));
        var actorService = factory(ActorTestFactory.CreateContext(), ActorTypeInformation.Get(typeof(TestActor)));

        Assert.Same(stateProvider, actorService.StateProvider);
    }

    private static ActorRegistration RegisteredActorRegistration(IContainer container)
    {
        return container.ComponentRegistry.Registrations
            .SelectMany(r => r.Services)
            .OfType<KeyedService>()
            .Select(s => s.ServiceKey)
            .OfType<ActorRegistration>()
            .Single();
    }

    public sealed class ReplicaDependency
    {
        public ReplicaDependency(ServiceContext context)
        {
            Context = context;
        }

        public ServiceContext Context
        {
            get;
        }
    }

    public class DependentActorService : ActorService
    {
        public DependentActorService(
            StatefulServiceContext context,
            ActorTypeInformation actorTypeInfo,
            ReplicaDependency dependency,
            IActorStateProvider? stateProvider = null)
            : base(context, actorTypeInfo, stateProvider: stateProvider ?? Substitute.For<IActorStateProvider>())
        {
            Dependency = dependency;
        }

        public ReplicaDependency Dependency
        {
            get;
        }
    }

    public class TestActor : Actor, ITestActor
    {
        public TestActor(ActorService actorService, ActorId actorId)
            : base(actorService, actorId)
        {
        }
    }
}
