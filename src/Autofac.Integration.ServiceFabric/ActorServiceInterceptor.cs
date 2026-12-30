// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Castle.DynamicProxy;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Interceptor that proxies actor services, closing their replica scope when Service Fabric closes or aborts them.
/// </summary>
[SuppressMessage("Microsoft.Performance", "CA1812", Justification = "Instantiated at runtime via dependency injection")]
internal sealed class ActorServiceInterceptor : IInterceptor
{
    // Service Fabric collects every idle actor within about two scans of a closed replica.
    private const int ScanIntervalsBeforeDeadline = 3;

    private readonly ActorReplicaScope _replicaScope;

    /// <summary>
    /// Initializes a new instance of the <see cref="ActorServiceInterceptor"/> class.
    /// </summary>
    /// <param name="replicaScope">
    /// The replica scope to close.
    /// </param>
    public ActorServiceInterceptor(ActorReplicaScope replicaScope)
    {
        _replicaScope = replicaScope;
    }

    /// <inheritdoc/>
    [SuppressMessage("Microsoft.Design", "CA1062", Justification = "The method is only called by Dynamic Proxy and always with a valid parameter.")]
    public void Intercept(IInvocation invocation)
    {
        invocation.Proceed();

        var methodName = invocation.Method.Name;
        if (methodName == "OnCloseAsync" || methodName == "OnAbort")
        {
            var scanInterval = ((ActorService)invocation.Proxy).Settings.ActorGarbageCollectionSettings.ScanIntervalInSeconds;
            var deadline = TimeSpan.FromSeconds(scanInterval * ScanIntervalsBeforeDeadline);
            invocation.RunOnCompletion(() => _replicaScope.Close(deadline), () => _replicaScope.CloseAsync(deadline));
        }
    }
}
