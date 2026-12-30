// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Integration.ServiceFabric.Specification.Test.Hosting.Scenarios;

namespace Autofac.Integration.ServiceFabric.Specification.Test.Hosting;

public sealed class RunServiceFabricTests
{
    [Fact]
    public void BuildDoesNotRegisterWithRuntime()
    {
        // Issue #84: Build() used to register with the runtime, so it failed outside a cluster.
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<HostedService>("HostedServiceType");
        builder.RegisterActor<HostedActor>();

        var exception = Record.Exception(() => builder.Build().Dispose());

        Assert.Null(exception);
    }

    [Fact]
    public async Task RunServiceFabricAsyncCompletesWhenCanceled()
    {
        using var container = new ContainerBuilder().Build();

        var (completedBeforeCancel, run) = await RunThenCancelAsync(container);

        Assert.False(completedBeforeCancel);
        Assert.True(run.IsCompletedSuccessfully);
    }

    private static async Task<(bool CompletedBeforeCancel, Task Run)> RunThenCancelAsync(ILifetimeScope lifetimeScope)
    {
        using var cancellation = new CancellationTokenSource();
        var run = lifetimeScope.RunServiceFabricAsync(cancellation.Token);
        var completedBeforeCancel = run.IsCompleted;
        await cancellation.CancelAsync();
        await run;
        return (completedBeforeCancel, run);
    }
}
