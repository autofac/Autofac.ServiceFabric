// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Core;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class ActorReplicaScopeTests
{
    public interface ITestActor : IActor
    {
    }

    [Fact]
    public void Close_NoActors()
    {
        var disposals = new List<string>();
        using var container = CreateContainer(disposals);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        replica.Scope.Resolve<ReplicaDependency>();

        replica.Close(TimeSpan.FromMinutes(5));

        Assert.Equal(["replica"], disposals);
        Assert.Throws<ObjectDisposedException>(() => CreateActor(replica, 1));
    }

    [Fact]
    public async Task CloseAsync_ActiveActor()
    {
        var disposals = new List<string>();
        using var container = CreateContainer(disposals);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        var actor = CreateActor(replica, 1);

        await replica.CloseAsync(TimeSpan.FromMinutes(5));

        Assert.Empty(disposals);
        await actor.Scope.DisposeAsync();
        Assert.Equal(["actor", "replica"], disposals);
    }

    // Issue #85: Service Fabric deactivates actors after the replica closes, so
    // they need the replica's components until then.
    [Fact]
    public async Task CloseAsync_ActorDeactivatesAfterClose()
    {
        var disposals = new List<string>();
        using var container = CreateContainer(disposals);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        var first = CreateActor(replica, 1);
        var second = CreateActor(replica, 2);

        await replica.CloseAsync(TimeSpan.FromMinutes(5));
        await first.Scope.DisposeAsync();

        Assert.Equal(["actor"], disposals);
        Assert.Same(second.Replica, second.Scope.Resolve<ReplicaDependency>());
        await second.Scope.DisposeAsync();
        Assert.Equal(["actor", "actor", "replica"], disposals);
    }

    [Fact]
    public async Task CloseAsync_CalledTwice()
    {
        var disposals = new List<string>();
        using var container = CreateContainer(disposals);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        var actor = CreateActor(replica, 1);

        await replica.CloseAsync(TimeSpan.FromMinutes(5));
        await replica.CloseAsync(TimeSpan.Zero);
        await Task.Delay(100);

        Assert.Empty(disposals);
        actor.Scope.Dispose();
        Assert.Equal(["actor", "replica"], disposals);
    }

    [Fact]
    public async Task CloseAsync_Deadline()
    {
        var disposals = new List<string>();
        using var container = CreateContainer(disposals);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });

        // Resolved before the actors, so it's disposed after the replica's other components.
        var tracker = replica.Scope.Resolve<DisposeTracker>();
        CreateActor(replica, 1);
        CreateActor(replica, 2);

        await replica.CloseAsync(TimeSpan.FromMilliseconds(10));
        await tracker.WhenDisposed;

        Assert.Equal(["actor", "actor", "replica"], disposals);
    }

    [Fact]
    public async Task CloseAsync_NoActors()
    {
        var disposals = new List<string>();
        using var container = CreateContainer(disposals);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        replica.Scope.Resolve<ReplicaDependency>();

        await replica.CloseAsync(TimeSpan.FromMinutes(5));

        Assert.Equal(["replica"], disposals);
    }

    [Fact]
    public void Constructor_ConfigurationAction()
    {
        using var container = new ContainerBuilder().Build();

        var replica = new ActorReplicaScope(container, "custom", b => b.RegisterInstance("registered"));

        Assert.Equal("custom", replica.Scope.Tag);
        Assert.Equal("registered", replica.Scope.Resolve<string>());
        Assert.Same(replica, replica.Scope.Resolve<ActorReplicaScope>());
    }

    [Fact]
    public void CreateActor_ActorScope()
    {
        using var container = CreateContainer([]);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        var actorService = ActorTestFactory.CreateActorService<TestActor>();
        var actorId = new ActorId(1);

        var actor = replica.CreateActor<TestActor>(actorService, actorId, (_, _) => { });

        Assert.Equal(Constants.ActorLifetimeScopeTag, actor.Scope.Tag);
        Assert.Same(actorService, actor.Scope.Resolve<ActorService>());
        Assert.Same(actorId, actor.Scope.Resolve<ActorId>());
    }

    [Fact]
    public void CreateActor_ResolveFails()
    {
        var disposals = new List<string>();
        var builder = new ContainerBuilder();
        builder.RegisterType<ReplicaDependency>().InstancePerServiceContext().OnRelease(_ => disposals.Add("replica"));
        builder.Register<FailingActor>(_ => throw new InvalidOperationException("failed"));
        using var container = builder.Build();
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        replica.Scope.Resolve<ReplicaDependency>();
        ILifetimeScope? callbackScope = null;

        Assert.Throws<DependencyResolutionException>(() =>
            replica.CreateActor<FailingActor>(ActorTestFactory.CreateActorService<TestActor>(), new ActorId(1), (scope, _) => callbackScope = scope));
        replica.Close(TimeSpan.FromMinutes(5));

        Assert.NotNull(callbackScope);
        Assert.Equal(Constants.ActorLifetimeScopeTag, callbackScope.Tag);
        Assert.Equal(["replica"], disposals);
    }

    [Fact]
    public void CreateActor_SharesReplicaInstances()
    {
        using var container = CreateContainer([]);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });

        var first = CreateActor(replica, 1);
        var second = CreateActor(replica, 2);

        Assert.Same(first.Replica, second.Replica);
        Assert.NotSame(first.Actor, second.Actor);
    }

    [Fact]
    public void Dispose_ActorScopeBeforeClose()
    {
        var disposals = new List<string>();
        using var container = CreateContainer(disposals);
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        var actor = CreateActor(replica, 1);

        actor.Scope.Dispose();

        Assert.Equal(["actor"], disposals);
        Assert.Same(actor.Replica, CreateActor(replica, 2).Replica);
    }

    private static IContainer CreateContainer(List<string> disposals)
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<ReplicaDependency>().InstancePerServiceContext().OnRelease(_ => disposals.Add("replica"));
        builder.RegisterType<ActorDependency>().InstancePerActor().OnRelease(_ => disposals.Add("actor"));
        builder.RegisterType<DisposeTracker>().InstancePerServiceContext();
        builder.RegisterType<TestActor>().InstancePerActor();
        return builder.Build();
    }

    private static TestActor CreateActor(ActorReplicaScope replica, long id)
    {
        return replica.CreateActor<TestActor>(ActorTestFactory.CreateActorService<TestActor>(), new ActorId(id), (_, _) => { });
    }

    public sealed class ActorDependency
    {
    }

    public sealed class ReplicaDependency
    {
    }

    public class FailingActor : Actor, ITestActor
    {
        public FailingActor(ActorService actorService, ActorId actorId)
            : base(actorService, actorId)
        {
        }
    }

    public class TestActor : Actor, ITestActor
    {
        public TestActor(ActorService actorService, ActorId actorId, ILifetimeScope scope, ReplicaDependency replica, ActorDependency actor)
            : base(actorService, actorId)
        {
            Scope = scope;
            Replica = replica;
            Actor = actor;
        }

        public ILifetimeScope Scope
        {
            get;
        }

        public ReplicaDependency Replica
        {
            get;
        }

        public ActorDependency Actor
        {
            get;
        }
    }
}
