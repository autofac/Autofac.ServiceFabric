// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;

namespace Test.Cluster.Application;

/// <summary>
/// A component shared within each service or actor service replica.
/// </summary>
public sealed class ContextDependency : IDisposable
{
    public ContextDependency(ServiceContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Service = context.ServiceName.ToString();
        Probe.Record(new ProbeEvent("context-created", Id, Service));
    }

    public int Id
    {
        get;
    } = Probe.NextId();

    public string Service
    {
        get;
    }

    public bool IsDisposed
    {
        get;
        private set;
    }

    public void Dispose()
    {
        IsDisposed = true;
        Probe.Record(new ProbeEvent("context-disposed", Id, Service));
    }
}
