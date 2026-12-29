// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using System.Numerics;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class StatelessServiceFactoryRegistrationTests
{
    [Fact]
    public void BeginServiceScope_ConfigurationAction()
    {
        var invocations = new List<string>();
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invocations.Add("global"));
        using var container = builder.Build();
        var factoryRegistration = (StatelessServiceFactoryRegistration)container.Resolve<IStatelessServiceFactoryRegistration>();

        using var scope = factoryRegistration.BeginServiceScope(
            container,
            CreateContext(),
            null,
            b =>
            {
                invocations.Add("registration");
                b.RegisterInstance("registered");
            });

        Assert.Equal(["global", "registration"], invocations);
        Assert.Equal("registered", scope.Resolve<string>());
    }

    [Fact]
    public void BeginServiceScope_NullConfigurationAction()
    {
        var invocations = new List<string>();
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invocations.Add("global"));
        using var container = builder.Build();
        var factoryRegistration = (StatelessServiceFactoryRegistration)container.Resolve<IStatelessServiceFactoryRegistration>();
        var context = CreateContext();

        using var scope = factoryRegistration.BeginServiceScope(container, context, null, null);

        Assert.Equal(["global"], invocations);
        Assert.Same(context, scope.Resolve<ServiceContext>());
    }

    [Fact]
    public void BeginServiceScope_LifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        using var container = builder.Build();
        var factoryRegistration = (StatelessServiceFactoryRegistration)container.Resolve<IStatelessServiceFactoryRegistration>();
        var context = CreateContext();

        using var tagged = factoryRegistration.BeginServiceScope(container, context, "custom", null);
        using var untagged = factoryRegistration.BeginServiceScope(container, context, null, null);

        Assert.Equal("custom", tagged.Tag);
        Assert.Equal("ServiceFabric", untagged.Tag);
    }

    private static StatelessServiceContext CreateContext()
    {
        var nodeContext = new NodeContext("node", new NodeId(BigInteger.One, BigInteger.One), BigInteger.One, "nodeType", "localhost");
        return new StatelessServiceContext(
            nodeContext,
            Substitute.For<ICodePackageActivationContext>(),
            "serviceType",
            new Uri("fabric:/app/service"),
            [],
            Guid.NewGuid(),
            1);
    }
}
