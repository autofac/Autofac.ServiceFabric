// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Test.Cluster.Application;

[StatePersistence(StatePersistence.Persisted)]
public class ProbeActor : Actor, IProbeActor
{
    private readonly ContextDependency _context;

    private readonly ActorDependency _dependency;

    public ProbeActor(ActorService actorService, ActorId actorId, ContextDependency context, ActorDependency dependency)
        : base(actorService, actorId)
    {
        _context = context;
        _dependency = dependency;
    }

    public Task<ActorReport> ReportAsync()
    {
        return Task.FromResult(new ActorReport
        {
            ActorDependencyId = _dependency.Id,
            ContextId = _context.Id,
            ActorServiceContextId = ((ProbeActorService)ActorService).Dependency.Id,
        });
    }

    protected override Task OnDeactivateAsync()
    {
        Probe.Record(new ProbeEvent("actor-deactivated", _dependency.Id, _context.Service, _context.Id, _context.IsDisposed));
        return Task.CompletedTask;
    }
}
