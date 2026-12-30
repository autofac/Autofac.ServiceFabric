// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Concurrent;

namespace Test.Cluster.Application;

/// <summary>
/// Records lifetime events in memory, for the web service to report to the test script.
/// </summary>
internal static class Probe
{
    private static readonly ConcurrentQueue<ProbeEvent> _events = new();

    private static int _lastId;

    public static int NextId()
    {
        return Interlocked.Increment(ref _lastId);
    }

    public static ProbeEvent[] GetEvents()
    {
        return [.. _events];
    }

    public static void Record(ProbeEvent probeEvent)
    {
        _events.Enqueue(probeEvent);
    }
}
