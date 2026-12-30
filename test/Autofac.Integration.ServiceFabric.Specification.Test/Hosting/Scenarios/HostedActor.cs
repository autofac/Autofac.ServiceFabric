// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric.Specification.Test.Hosting.Scenarios;

public class HostedActor : Actor, IHostedActor
{
    public HostedActor(ActorService actorService, ActorId actorId)
        : base(actorService, actorId)
    {
    }
}
