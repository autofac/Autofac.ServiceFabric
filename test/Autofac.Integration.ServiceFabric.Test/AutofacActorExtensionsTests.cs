// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Autofac.Core;
using Autofac.Core.Lifetime;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;
using Test.Scenario.InternalsVisible;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class AutofacActorExtensionsTests
{
    [Fact]
    public void RegisterActor_ActorServiceType()
    {
        var builder = new ContainerBuilder();
        builder.RegisterActor<Actor1>(typeof(CustomActorService));

        using var container = builder.Build();

        var registration = container.ComponentRegistry.Registrations.Single(r => r.Services.OfType<KeyedService>().Any(s => s.ServiceKey is ActorRegistration));
        var service = Assert.IsType<KeyedService>(Assert.Single(registration.Services));
        Assert.Equal(typeof(ActorService), service.ServiceType);
        Assert.True(typeof(CustomActorService).IsAssignableFrom(registration.Activator.LimitType));
        Assert.Equal(InstanceSharing.None, registration.Sharing);
        const string MetadataKey = "Autofac.Extras.DynamicProxy.RegistrationExtensions.InterceptorsPropertyName";
        var interceptorServices = registration.Metadata[MetadataKey] as IEnumerable<Service>;
        Assert.NotNull(interceptorServices);
        Assert.Contains(new TypedService(typeof(ActorServiceInterceptor)), interceptorServices);
        Assert.False(container.IsRegistered<CustomActorService>());
    }

    [Fact]
    public void RegisterActor_ActorServiceTypeNotActorService()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(() => builder.RegisterActor<Actor1>(typeof(BadActorService)));

        Assert.Equal(typeof(BadActorService).GetInvalidActorServiceTypeErrorMessage(), exception.Message);
    }

    [Fact]
    public void RegisterActor_ActorServiceTypeSealed()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(() => builder.RegisterActor<Actor1>(typeof(SealedActorService)));

        Assert.Equal(typeof(SealedActorService).GetInvalidProxyTypeErrorMessage(), exception.Message);
    }

    [Fact]
    public async Task RegisterActor_CalledFromModuleLoad()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(new ActorModule());
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<Actor1>();
        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor1>(container, Registration(null, null, null, null, null), token);
    }

    [Fact]
    public async Task RegisterActor_ConfigurationAction()
    {
        var builder = new ContainerBuilder();
        Action<ContainerBuilder> configurationAction = _ => { };
        builder.RegisterActor<Actor1>(configurationAction: configurationAction);
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor1>(container, Registration(null, null, null, null, configurationAction), token);
    }

    [Fact]
    public async Task RegisterActor_DefaultArguments()
    {
        var builder = new ContainerBuilder();
        builder.RegisterActor<Actor1>();
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor1>(container, Registration(null, null, null, null, null), token);
    }

    [Fact]
    public void RegisterActor_ExternallyOwned()
    {
        var builder = new ContainerBuilder();
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);
        builder.RegisterActor<Actor1>().ExternallyOwned();

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(Actor1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public void RegisterActor_InstancePerDependency()
    {
        var builder = new ContainerBuilder();
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);
        builder.RegisterActor<Actor1>().InstancePerDependency();

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(Actor1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public void RegisterActor_InternalsVisibleActorType()
    {
        var builder = new ContainerBuilder();
        builder.RegisterActor<InternalsVisibleActor>();
        builder.RegisterInstance(Substitute.For<IActorFactoryRegistration>());

        var container = builder.Build();

        container.AssertRegistered<InternalsVisibleActor>();
    }

    [Fact]
    public void RegisterActor_LifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        const string LifetimeScopeTag = "Tag";
        builder.RegisterActor<Actor1>(lifetimeScopeTag: LifetimeScopeTag);
        builder.RegisterInstance(Substitute.For<IActorFactoryRegistration>());

        var container = builder.Build();

        container.AssertSharing<Actor1>(InstanceSharing.Shared);
        container.AssertLifetime<Actor1, MatchingScopeLifetime>();
        container.AssertOwnership<Actor1>(InstanceOwnership.OwnedByLifetimeScope);

        var lifetime = (MatchingScopeLifetime)container.RegistrationFor<Actor1>().Lifetime;
        Assert.Equal([Constants.ActorLifetimeScopeTag], lifetime.TagsToMatch);
    }

    [Fact]
    public async Task RegisterActor_LifetimeScopeTagFactoryCallback()
    {
        var builder = new ContainerBuilder();
        const string LifetimeScopeTag = "Tag";
        builder.RegisterActor<Actor1>(lifetimeScopeTag: LifetimeScopeTag);
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<Actor1>();
        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor1>(container, Registration(null, null, null, LifetimeScopeTag, null), token);
    }

    [Fact]
    public async Task RegisterActor_MultipleRegistrationsWithConfigurationActions()
    {
        var builder = new ContainerBuilder();
        Action<ContainerBuilder> configurationAction1 = _ => { };
        Action<ContainerBuilder> configurationAction2 = _ => { };
        builder.RegisterActor<Actor1>(configurationAction: configurationAction1);
        builder.RegisterActor<Actor2>(configurationAction: configurationAction2);
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor1>(container, Registration(null, null, null, null, configurationAction1), token);
        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor2>(container, Registration(null, null, null, null, configurationAction2), token);
    }

    [Fact]
    public void RegisterActor_NoLifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        builder.RegisterActor<Actor1>();
        builder.RegisterInstance(Substitute.For<IActorFactoryRegistration>());

        var container = builder.Build();

        container.AssertSharing<Actor1>(InstanceSharing.Shared);
        container.AssertLifetime<Actor1, MatchingScopeLifetime>();
        container.AssertOwnership<Actor1>(InstanceOwnership.OwnedByLifetimeScope);

        var lifetime = (MatchingScopeLifetime)container.RegistrationFor<Actor1>().Lifetime;
        Assert.Equal([Constants.ActorLifetimeScopeTag], lifetime.TagsToMatch);
    }

    [Fact]
    public void RegisterActor_NonPublicType()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(() => builder.RegisterActor<InternalActor>());

        Assert.Equal(typeof(InternalActor).GetInvalidProxyTypeErrorMessage(), exception.Message);
    }

    [Fact]
    public void RegisterActor_NullBuilder()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => AutofacActorExtensions.RegisterActor<Actor1>(null!));

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void RegisterActor_ProvidedType()
    {
        var builder = new ContainerBuilder();
        builder.RegisterActor<Actor1>();
        builder.RegisterInstance(Substitute.For<IActorFactoryRegistration>());

        var container = builder.Build();

        container.AssertRegistered<Actor1>();
    }

    [Fact]
    public void RegisterActor_SealedType()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(() => builder.RegisterActor<SealedActor>());

        Assert.Equal(typeof(SealedActor).GetInvalidProxyTypeErrorMessage(), exception.Message);
    }

    [Fact]
    public async Task RegisterActor_Settings()
    {
        var builder = new ContainerBuilder();
        var settings = new ActorServiceSettings();
        builder.RegisterActor<Actor1>(settings: settings);
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<Actor1>();
        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor1>(container, Registration(null, null, settings, null, null), token);
    }

    [Fact]
    public void RegisterActor_SingleInstance()
    {
        var builder = new ContainerBuilder();
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);
        builder.RegisterActor<Actor1>().SingleInstance();

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(Actor1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public async Task RegisterActor_StateManagerFactory()
    {
        var builder = new ContainerBuilder();

        Func<ActorBase, IActorStateProvider, IActorStateManager> stateManagerFactory = (actor, provider) => null!;
        builder.RegisterActor<Actor1>(stateManagerFactory: stateManagerFactory);
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<Actor1>();
        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor1>(container, Registration(stateManagerFactory, null, null, null, null), token);
    }

    [Fact]
    public async Task RegisterActor_StateProvider()
    {
        var builder = new ContainerBuilder();
        var stateProvider = Substitute.For<IActorStateProvider>();
        builder.RegisterActor<Actor1>(stateProvider: stateProvider);
        var factoryMock = Substitute.For<IActorFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<Actor1>();
        await factoryMock.Received(1).RegisterActorFactoryAsync<Actor1>(container, Registration(null, stateProvider, null, null, null), token);
    }

    [Fact]
    public void RegisterActor_WithServiceFabricSupport()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        builder.RegisterInstance(Substitute.For<IActorFactoryRegistration>());
        builder.RegisterActor<Actor1>();

        var container = builder.Build();

        var registration = container.RegistrationFor<Actor1>();
        const string MetadataKey = "Autofac.Extras.DynamicProxy.RegistrationExtensions.InterceptorsPropertyName";
        var interceptorServices = registration.Metadata[MetadataKey] as IEnumerable<Service>;
        Assert.NotNull(interceptorServices);
        Assert.Contains(new TypedService(typeof(ActorInterceptor)), interceptorServices);
    }

    [Fact]
    public void RegisterActor_WithoutServiceFabricSupport()
    {
        var builder = new ContainerBuilder();
        builder.RegisterActor<Actor1>();
        builder.RegisterInstance(Substitute.For<IActorFactoryRegistration>());

        using var container = builder.Build();

        Assert.Single(container.Resolve<IEnumerable<IActorFactoryRegistration>>().OfType<ActorFactoryRegistration>());
    }

    private static ActorRegistration Registration(
        Func<ActorBase, IActorStateProvider, IActorStateManager>? stateManagerFactory,
        IActorStateProvider? stateProvider,
        ActorServiceSettings? settings,
        object? lifetimeScopeTag,
        Action<ContainerBuilder>? configurationAction)
    {
        return Arg.Is<ActorRegistration>(r =>
            Equals(r.StateManagerFactory, stateManagerFactory) &&
            Equals(r.StateProvider, stateProvider) &&
            Equals(r.Settings, settings) &&
            Equals(r.LifetimeScopeTag, lifetimeScopeTag) &&
            Equals(r.ConfigurationAction, configurationAction));
    }

    internal class BadActorService
    {
    }

    public class CustomActorService : ActorService
    {
        public CustomActorService(StatefulServiceContext context, ActorTypeInformation actorTypeInfo)
            : base(context, actorTypeInfo)
        {
        }
    }

    public sealed class SealedActorService : ActorService
    {
        public SealedActorService(StatefulServiceContext context, ActorTypeInformation actorTypeInfo)
            : base(context, actorTypeInfo)
        {
        }
    }

    public class ActorModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterActor<Actor1>();
        }
    }

    public class Actor1 : Actor
    {
        public Actor1(ActorService actorService, ActorId actorId)
            : base(actorService, actorId)
        {
        }
    }

    public class Actor2 : Actor
    {
        public Actor2(ActorService actorService, ActorId actorId)
            : base(actorService, actorId)
        {
        }
    }

    public sealed class SealedActor : Actor
    {
        public SealedActor(ActorService actorService, ActorId actorId)
            : base(actorService, actorId)
        {
        }
    }

    internal class InternalActor : Actor
    {
        public InternalActor(ActorService actorService, ActorId actorId)
            : base(actorService, actorId)
        {
        }
    }
}
