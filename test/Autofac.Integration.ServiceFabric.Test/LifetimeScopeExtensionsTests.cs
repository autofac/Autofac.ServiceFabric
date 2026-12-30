// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class LifetimeScopeExtensionsTests
{
    [Fact]
    public async Task RunServiceFabricAsync_CanceledBeforeRegistration()
    {
        var builder = new ContainerBuilder();
        builder.RegisterInstance(new RuntimeRegistration((_, token) => Task.FromCanceled(token)));
        using var container = builder.Build();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => container.RunServiceFabricAsync(cancellation.Token));
    }

    [Fact]
    public async Task RunServiceFabricAsync_MultipleRegistrations()
    {
        var builder = new ContainerBuilder();
        var invocations = new List<string>();
        builder.RegisterInstance(new RuntimeRegistration((_, _) => Record(invocations, "first")));
        builder.RegisterInstance(new RuntimeRegistration((_, _) => Record(invocations, "second")));
        using var container = builder.Build();

        await container.RunUntilRegisteredAsync();

        Assert.Equal(["first", "second"], invocations);
    }

    [Fact]
    public async Task RunServiceFabricAsync_NullLifetimeScope()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => LifetimeScopeExtensions.RunServiceFabricAsync(null!));
    }

    [Fact]
    public async Task RunServiceFabricAsync_RegistrationFails()
    {
        var builder = new ContainerBuilder();
        builder.RegisterInstance(new RuntimeRegistration((_, _) => Task.FromException(new InvalidOperationException())));
        using var container = builder.Build();

        await Assert.ThrowsAsync<InvalidOperationException>(() => container.RunServiceFabricAsync());
    }

    private static Task Record(List<string> invocations, string name)
    {
        invocations.Add(name);
        return Task.CompletedTask;
    }
}
