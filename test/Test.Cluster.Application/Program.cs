// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac;
using Autofac.Integration.ServiceFabric;
using Microsoft.ServiceFabric.Actors.Runtime;
using Test.Cluster.Application;

var builder = new ContainerBuilder();
builder.RegisterType<ContextDependency>().InstancePerServiceContext();
builder.RegisterType<ActorDependency>().InstancePerActor();
builder.RegisterStatelessService<WebService>("WebServiceType");
builder.RegisterStatefulService<ProbeStatefulService>("ProbeStatefulServiceType");

// The long idle timeout keeps actors active until their replica closes, and the
// short scan interval has Service Fabric deactivate them seconds after it does.
builder.RegisterActor<ProbeActor>(
    typeof(ProbeActorService),
    settings: new ActorServiceSettings
    {
        ActorGarbageCollectionSettings = new ActorGarbageCollectionSettings(idleTimeoutInSeconds: 600, scanIntervalInSeconds: 1),
    });

await using var container = builder.Build();
await container.RunServiceFabricAsync();
