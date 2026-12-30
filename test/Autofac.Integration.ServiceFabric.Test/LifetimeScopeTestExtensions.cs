// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric.Test;

internal static class LifetimeScopeTestExtensions
{
    // Registers the container's types with substitute factories, then stops hosting. Returns the
    // token passed to the factories so tests can check it was forwarded.
    internal static async Task<CancellationToken> RunUntilRegisteredAsync(this ILifetimeScope lifetimeScope)
    {
        using var cancellation = new CancellationTokenSource();
        var run = lifetimeScope.RunServiceFabricAsync(cancellation.Token);
        await cancellation.CancelAsync();
        await run;
        return cancellation.Token;
    }
}
