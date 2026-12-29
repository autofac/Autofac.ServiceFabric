// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Core;

namespace Autofac.Integration.ServiceFabric.Specification.Test.LifetimeScopes;

public sealed class InstancePerServiceContextTests
{
    [Fact]
    public void ResolveFromNestedScopeSharesServiceScopeInstance()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<object>().InstancePerServiceContext();
        using var container = builder.Build();
        using var serviceScope = container.BeginLifetimeScope("ServiceFabric");
        using var nestedScope = serviceScope.BeginLifetimeScope();

        Assert.Same(serviceScope.Resolve<object>(), nestedScope.Resolve<object>());
    }

    [Fact]
    public void ResolveFromSeparateServiceScopesReturnsSeparateInstances()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<object>().InstancePerServiceContext();
        using var container = builder.Build();
        using var first = container.BeginLifetimeScope("ServiceFabric");
        using var second = container.BeginLifetimeScope("ServiceFabric");

        Assert.NotSame(first.Resolve<object>(), second.Resolve<object>());
    }

    [Fact]
    public void ResolveOutsideServiceScopeThrows()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<object>().InstancePerServiceContext();
        using var container = builder.Build();

        Assert.Throws<DependencyResolutionException>(() => container.Resolve<object>());
    }

    [Fact]
    public void ResolveWithCustomLifetimeScopeTagSharesInstance()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<object>().InstancePerServiceContext("custom");
        using var container = builder.Build();
        using var serviceScope = container.BeginLifetimeScope("custom");
        using var nestedScope = serviceScope.BeginLifetimeScope();

        Assert.Same(serviceScope.Resolve<object>(), nestedScope.Resolve<object>());
    }
}
