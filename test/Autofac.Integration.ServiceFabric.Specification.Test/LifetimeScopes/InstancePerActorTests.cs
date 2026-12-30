// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Core;

namespace Autofac.Integration.ServiceFabric.Specification.Test.LifetimeScopes;

public sealed class InstancePerActorTests
{
    private const string ActorTag = "ServiceFabricActor";

    [Fact]
    public void ResolveFromNestedScopeSharesActorScopeInstance()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<object>().InstancePerActor();
        using var container = builder.Build();
        using var replicaScope = container.BeginLifetimeScope("ServiceFabric");
        using var actorScope = replicaScope.BeginLifetimeScope(ActorTag);
        using var nestedScope = actorScope.BeginLifetimeScope();

        Assert.Same(actorScope.Resolve<object>(), nestedScope.Resolve<object>());
    }

    [Fact]
    public void ResolveFromReplicaScopeThrows()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<object>().InstancePerActor();
        using var container = builder.Build();
        using var replicaScope = container.BeginLifetimeScope("ServiceFabric");

        Assert.Throws<DependencyResolutionException>(() => replicaScope.Resolve<object>());
    }

    [Fact]
    public void ResolveFromSeparateActorScopesReturnsSeparateInstances()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<object>().InstancePerActor();
        using var container = builder.Build();
        using var replicaScope = container.BeginLifetimeScope("ServiceFabric");
        using var first = replicaScope.BeginLifetimeScope(ActorTag);
        using var second = replicaScope.BeginLifetimeScope(ActorTag);

        Assert.NotSame(first.Resolve<object>(), second.Resolve<object>());
    }

    [Fact]
    public void ServiceContextInstanceIsSharedByActorScopes()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<object>().InstancePerServiceContext();
        using var container = builder.Build();
        using var replicaScope = container.BeginLifetimeScope("ServiceFabric");
        using var first = replicaScope.BeginLifetimeScope(ActorTag);
        using var second = replicaScope.BeginLifetimeScope(ActorTag);

        Assert.Same(first.Resolve<object>(), second.Resolve<object>());
    }
}
