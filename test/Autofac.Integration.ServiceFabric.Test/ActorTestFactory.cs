// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using System.Numerics;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric.Test;

internal static class ActorTestFactory
{
    public static ActorService CreateActorService<TActor>(ActorServiceSettings? settings = null)
        where TActor : ActorBase
    {
        return new ActorService(
            CreateContext(),
            ActorTypeInformation.Get(typeof(TActor)),
            stateProvider: Substitute.For<IActorStateProvider>(),
            settings: settings);
    }

    public static StatefulServiceContext CreateContext()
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

    public static Task WhenEndingAsync(this ILifetimeScope lifetimeScope)
    {
        var ending = new TaskCompletionSource();
        lifetimeScope.CurrentScopeEnding += (_, _) => ending.TrySetResult();
        return ending.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
}
