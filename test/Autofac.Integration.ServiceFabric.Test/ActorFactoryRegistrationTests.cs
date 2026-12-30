// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using System.Numerics;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class ActorFactoryRegistrationTests
{
    public interface ITestActor : IActor
    {
    }

    [Fact]
    public void BeginActorScope_ConfigurationAction()
    {
        var invocations = new List<string>();
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invocations.Add("global"));
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var context = CreateContext();

        using var scope = factoryRegistration.BeginActorScope(
            container,
            context,
            CreateActorService(context),
            new ActorId(1),
            null,
            b =>
            {
                invocations.Add("registration");
                b.RegisterInstance("registered");
            });

        Assert.Equal(["global", "registration"], invocations);
        Assert.Equal("registered", scope.Resolve<string>());
    }

    [Fact]
    public void BeginActorScope_NullConfigurationAction()
    {
        var invocations = new List<string>();
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invocations.Add("global"));
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var context = CreateContext();
        var actorId = new ActorId(1);

        using var scope = factoryRegistration.BeginActorScope(container, context, CreateActorService(context), actorId, null, null);

        Assert.Equal(["global"], invocations);
        Assert.Same(actorId, scope.Resolve<ActorId>());
    }

    [Fact]
    public void BeginActorScope_LifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var context = CreateContext();

        using var tagged = factoryRegistration.BeginActorScope(container, context, CreateActorService(context), new ActorId(1), "custom", null);
        using var untagged = factoryRegistration.BeginActorScope(container, context, CreateActorService(context), new ActorId(1), null, null);

        Assert.Equal("custom", tagged.Tag);
        Assert.Equal("ServiceFabric", untagged.Tag);
    }

    [Fact]
    public void CreateActorServiceFactory_StateProvider()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        using var container = builder.Build();
        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var stateProvider = Substitute.For<IActorStateProvider>();

        var factory = factoryRegistration.CreateActorServiceFactory<TestActor>(container, new ActorRegistration(typeof(ActorService), null, stateProvider, null, null, null));
        var actorService = factory(CreateContext(), ActorTypeInformation.Get(typeof(TestActor)));

        Assert.Same(stateProvider, actorService.StateProvider);
    }

    private static ActorService CreateActorService(StatefulServiceContext context)
    {
        return new ActorService(
            context,
            ActorTypeInformation.Get(typeof(TestActor)),
            stateProvider: Substitute.For<IActorStateProvider>());
    }

    private static StatefulServiceContext CreateContext()
    {
        var nodeContext = new NodeContext("node", new NodeId(BigInteger.One, BigInteger.One), BigInteger.One, "nodeType", "localhost");
        return new StatefulServiceContext(
            nodeContext,
            Substitute.For<ICodePackageActivationContext>(),
            "serviceType",
            new Uri("fabric:/app/service"),
            [],
            Guid.NewGuid(),
            1);
    }

    public class TestActor : Actor, ITestActor
    {
        public TestActor(ActorService actorService, ActorId actorId)
            : base(actorService, actorId)
        {
        }
    }
}
