// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Reflection;
using IInvocation = Castle.DynamicProxy.IInvocation;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class ActorInterceptorTests
{
    [Fact]
    public async Task Intercept_IncompleteDeactivateTask()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<DisposeTracker>().InstancePerLifetimeScope();
        using var container = builder.Build();
        var lifetimeScope = container.BeginLifetimeScope();
        var tracker = lifetimeScope.Resolve<DisposeTracker>();

        var method = Substitute.For<MethodInfo>();
        method.Name.Returns("OnDeactivateAsync");

        var deactivate = new TaskCompletionSource();
        var invocation = Substitute.For<IInvocation>();
        invocation.Method.Returns(method);
        invocation.ReturnValue = deactivate.Task;

        var interceptor = new ActorInterceptor(lifetimeScope);

        interceptor.Intercept(invocation);

        Assert.False(tracker.IsDisposed);
        deactivate.SetResult();
        await (Task)invocation.ReturnValue;
        Assert.True(tracker.IsDisposed);
    }

    [Fact]
    public void Intercept_OnDeactivateAsyncInvocation()
    {
        var lifetimeScope = Substitute.For<ILifetimeScope>();

        var method = Substitute.For<MethodInfo>();
        method.Name.Returns("OnDeactivateAsync");

        var invocation = Substitute.For<IInvocation>();
        invocation.Method.Returns(method);

        var interceptor = new ActorInterceptor(lifetimeScope);

        interceptor.Intercept(invocation);

        lifetimeScope.Received(1).Dispose();
        invocation.Received(1).Proceed();
    }
}
