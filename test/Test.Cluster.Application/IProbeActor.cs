// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.ServiceFabric.Actors;

namespace Test.Cluster.Application;

public interface IProbeActor : IActor
{
    Task<ActorReport> ReportAsync();
}
