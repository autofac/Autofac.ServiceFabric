// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Extension methods for hosting Service Fabric services and actors from a built container.
/// </summary>
public static class LifetimeScopeExtensions
{
    /// <summary>
    /// Registers with the Service Fabric runtime every service and actor type registered with Autofac, then keeps
    /// them hosted until <paramref name="cancellationToken"/> is canceled.
    /// </summary>
    /// <param name="lifetimeScope">
    /// The container, or a lifetime scope that outlives the services. Service and actor lifetime scopes
    /// begin from it.
    /// </param>
    /// <param name="cancellationToken">
    /// The token that stops hosting. Pass <see cref="CancellationToken.None"/> to host until the process exits.
    /// </param>
    /// <returns>
    /// A task that completes when <paramref name="cancellationToken"/> is canceled.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="lifetimeScope"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is canceled before registration with the Service Fabric
    /// runtime finishes.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Building the container doesn't contact Service Fabric, so you can resolve components, warm caches,
    /// or build the container in tests before calling this. Types are registered with the Service Fabric
    /// runtime in the order they were registered with Autofac. Don't dispose <paramref name="lifetimeScope"/>
    /// until the returned task completes.
    /// </para>
    /// </remarks>
    public static async Task RunServiceFabricAsync(this ILifetimeScope lifetimeScope, CancellationToken cancellationToken = default)
    {
        if (lifetimeScope == null)
        {
            throw new ArgumentNullException(nameof(lifetimeScope));
        }

        foreach (var registration in lifetimeScope.Resolve<IEnumerable<RuntimeRegistration>>())
        {
            await registration.RegisterAsync(lifetimeScope, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Cancellation is how hosting ends, not a failure.
        }
    }
}
