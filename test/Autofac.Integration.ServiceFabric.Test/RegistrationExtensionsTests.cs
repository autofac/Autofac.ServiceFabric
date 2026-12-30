// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class RegistrationExtensionsTests
{
    [Fact]
    public void InstancePerActor_NullRegistration()
    {
        Assert.Throws<ArgumentNullException>(() => RegistrationExtensions.InstancePerActor<object, object, object>(null!));
    }

    [Fact]
    public void InstancePerServiceContext_NullRegistration()
    {
        Assert.Throws<ArgumentNullException>(() => RegistrationExtensions.InstancePerServiceContext<object, object, object>(null!));
    }

    [Fact]
    public void RegisterServiceFabricSupport_CalledTwice()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        builder.RegisterServiceFabricSupport();

        var container = builder.Build();

        var actorInterceptors = container.Resolve<IEnumerable<ActorInterceptor>>().ToArray();
        Assert.Single(actorInterceptors);

        var serviceInterceptors = container.Resolve<IEnumerable<ServiceInterceptor>>().ToArray();
        Assert.Single(serviceInterceptors);
    }

    [Fact]
    public void RegisterServiceFabricSupport_NullBuilder()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => RegistrationExtensions.RegisterServiceFabricSupport(null!));

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void RegisterServiceFabricSupport_NullBuilderWithOptions()
    {
        Assert.Throws<ArgumentNullException>(() => RegistrationExtensions.RegisterServiceFabricSupport(null!, _ => { }));
    }

    [Fact]
    public void RegisterServiceFabricSupport_NullOptionsCallback()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport(null);
        using var container = builder.Build();

        Assert.True(container.IsRegistered<IStatelessServiceFactoryRegistration>());
    }
}
