// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Reflection;
using IInvocation = Castle.DynamicProxy.IInvocation;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class ServiceInterceptorTests
{
    [Fact]
    public async Task Intercept_IncompleteCloseTask()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<DisposeTracker>().InstancePerLifetimeScope();
        using var container = builder.Build();
        var lifetimeScope = container.BeginLifetimeScope();
        var tracker = lifetimeScope.Resolve<DisposeTracker>();

        var method = Substitute.For<MethodInfo>();
        method.Name.Returns("OnCloseAsync");

        var close = new TaskCompletionSource();
        var invocation = Substitute.For<IInvocation>();
        invocation.Method.Returns(method);
        invocation.ReturnValue = close.Task;

        var interceptor = new ServiceInterceptor(lifetimeScope);

        interceptor.Intercept(invocation);

        Assert.False(tracker.IsDisposed);
        close.SetResult();
        await (Task)invocation.ReturnValue;
        Assert.True(tracker.IsDisposed);
    }

    [Theory]
    [InlineData("OnCloseAsync")]
    [InlineData("OnAbort")]
    public void Intercept_TriggerMethod(string methodName)
    {
        var lifetimeScope = Substitute.For<ILifetimeScope>();

        var method = Substitute.For<MethodInfo>();
        method.Name.Returns(methodName);

        var invocation = Substitute.For<IInvocation>();
        invocation.Method.Returns(method);

        var interceptor = new ServiceInterceptor(lifetimeScope);

        interceptor.Intercept(invocation);

        lifetimeScope.Received(1).Dispose();
        invocation.Received(1).Proceed();
    }
}
