// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Test.Cluster.Application;

/// <summary>
/// A custom actor service with a dependency on the replica's context.
/// </summary>
public class ProbeActorService : ActorService
{
    public ProbeActorService(
        StatefulServiceContext context,
        ActorTypeInformation actorTypeInfo,
        Func<ActorService, ActorId, ActorBase> actorFactory,
        ActorServiceSettings settings,
        ContextDependency dependency)
        : base(context, actorTypeInfo, actorFactory, settings: settings)
    {
        Dependency = dependency;
    }

    public ContextDependency Dependency
    {
        get;
    }
}
