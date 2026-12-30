// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Test.Cluster.Application;

/// <summary>
/// A component owned by one actor.
/// </summary>
public sealed class ActorDependency : IDisposable
{
    private readonly ContextDependency _context;

    public ActorDependency(ContextDependency context)
    {
        _context = context;
    }

    public int Id
    {
        get;
    } = Probe.NextId();

    public void Dispose()
    {
        Probe.Record(new ProbeEvent("actor-disposed", Id, _context.Service, _context.Id, _context.IsDisposed));
    }
}
