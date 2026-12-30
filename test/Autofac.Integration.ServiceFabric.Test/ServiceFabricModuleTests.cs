// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class ServiceFabricModuleTests
{
    [Fact]
    public void RegisterServiceFabricSupport_ActorFactoryDefaultConfigurationAction()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        var container = builder.Build();

        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        Assert.NotNull(factoryRegistration.ConfigurationAction);
    }

    [Fact]
    public void RegisterServiceFabricSupport_ActorFactoryDefaultConstructorExceptionCallback()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        var container = builder.Build();

        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        Assert.NotNull(factoryRegistration.ConstructorExceptionCallback);
    }

    [Fact]
    public void RegisterServiceFabricSupport_ActorFactoryProvidedConfigurationAction()
    {
        var builder = new ContainerBuilder();
        var invoked = false;
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invoked = true);
        var container = builder.Build();

        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        factoryRegistration.ConfigurationAction(new ContainerBuilder());

        Assert.True(invoked);
    }

    [Fact]
    public void RegisterServiceFabricSupport_ActorFactoryProvidedConstructorExceptionCallback()
    {
        var builder = new ContainerBuilder();
        Exception? capturedException = null;
        ILifetimeScope? capturedScope = null;
        void ConstructorExceptionCallback(ILifetimeScope scope, Exception ex)
        {
            capturedScope = scope;
            capturedException = ex;
        }

        builder.RegisterServiceFabricSupport(options => options.OnConstructorException = ConstructorExceptionCallback);
        var container = builder.Build();

        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        var thrownException = new Exception("Failed to construct instance");
        using var serviceScope = container.BeginLifetimeScope();
        factoryRegistration.ConstructorExceptionCallback(serviceScope, thrownException);

        Assert.Same(thrownException, capturedException);
        Assert.Same(serviceScope, capturedScope);
    }

    [Fact]
    public void RegisterServiceFabricSupport_CalledAgainWithOptions()
    {
        // Issue #83: 6.x ignored a second call, dropping its callbacks.
        var builder = new ContainerBuilder();
        var invoked = false;
        builder.RegisterServiceFabricSupport();
        builder.RegisterServiceFabricSupport(o => o.ConfigureScope = _ => invoked = true);
        using var container = builder.Build();

        var factoryRegistration = (StatelessServiceFactoryRegistration)container.Resolve<IStatelessServiceFactoryRegistration>();
        factoryRegistration.ConfigurationAction(new ContainerBuilder());

        Assert.True(invoked);
    }

    [Fact]
    public void RegisterServiceFabricSupport_CalledAfterServiceRegistration()
    {
        var builder = new ContainerBuilder();
        var invoked = false;
        builder.RegisterStatelessService<StatelessService1>("ServiceType");
        builder.RegisterServiceFabricSupport(o => o.ConfigureScope = _ => invoked = true);
        builder.RegisterInstance(Substitute.For<IStatelessServiceFactoryRegistration>());
        using var container = builder.Build();

        var factoryRegistration = container.Resolve<IEnumerable<IStatelessServiceFactoryRegistration>>().OfType<StatelessServiceFactoryRegistration>().Single();
        factoryRegistration.ConfigurationAction(new ContainerBuilder());

        Assert.True(invoked);
    }

    [Fact]
    public void RegisterServiceFabricSupport_RepeatedCalls()
    {
        var builder = new ContainerBuilder();
        var invocations = new List<string>();
        builder.RegisterServiceFabricSupport(o => o.ConfigureScope = _ => invocations.Add("first"));
        builder.RegisterServiceFabricSupport(o => o.ConfigureScope += _ => invocations.Add("second"));
        builder.RegisterServiceFabricSupport(o => o.OnConstructorException = (_, _) => invocations.Add("exception"));
        using var container = builder.Build();

        var factoryRegistration = (ActorFactoryRegistration)container.Resolve<IActorFactoryRegistration>();
        factoryRegistration.ConfigurationAction(new ContainerBuilder());
        using var scope = container.BeginLifetimeScope();
        factoryRegistration.ConstructorExceptionCallback(scope, new InvalidOperationException());

        Assert.Equal(["first", "second", "exception"], invocations);
    }

    [Theory]
    [InlineData(typeof(ActorInterceptor))]
    [InlineData(typeof(ServiceInterceptor))]
    [InlineData(typeof(IActorFactoryRegistration))]
    [InlineData(typeof(IStatefulServiceFactoryRegistration))]
    [InlineData(typeof(IStatelessServiceFactoryRegistration))]
    public void RegisterServiceFabricSupport_RequiredSupportType(Type interceptorType)
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        var container = builder.Build();

        Assert.True(container.IsRegistered(interceptorType));
    }

    [Fact]
    public void RegisterServiceFabricSupport_StatefulFactoryDefaultConfigurationAction()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        var container = builder.Build();

        var factoryRegistration = (StatefulServiceFactoryRegistration)container.Resolve<IStatefulServiceFactoryRegistration>();
        Assert.NotNull(factoryRegistration.ConfigurationAction);
    }

    [Fact]
    public void RegisterServiceFabricSupport_StatefulFactoryDefaultConstructorExceptionCallback()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        var container = builder.Build();

        var factoryRegistration = (StatefulServiceFactoryRegistration)container.Resolve<IStatefulServiceFactoryRegistration>();
        Assert.NotNull(factoryRegistration.ConstructorExceptionCallback);
    }

    [Fact]
    public void RegisterServiceFabricSupport_StatefulFactoryProvidedConfigurationAction()
    {
        var builder = new ContainerBuilder();
        var invoked = false;
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invoked = true);
        var container = builder.Build();

        var factoryRegistration = (StatefulServiceFactoryRegistration)container.Resolve<IStatefulServiceFactoryRegistration>();
        factoryRegistration.ConfigurationAction(new ContainerBuilder());

        Assert.True(invoked);
    }

    [Fact]
    public void RegisterServiceFabricSupport_StatefulFactoryProvidedConstructorExceptionCallback()
    {
        var builder = new ContainerBuilder();
        Exception? capturedException = null;
        ILifetimeScope? capturedScope = null;
        void ConstructorExceptionCallback(ILifetimeScope scope, Exception ex)
        {
            capturedScope = scope;
            capturedException = ex;
        }

        builder.RegisterServiceFabricSupport(options => options.OnConstructorException = ConstructorExceptionCallback);
        var container = builder.Build();

        var factoryRegistration = (StatefulServiceFactoryRegistration)container.Resolve<IStatefulServiceFactoryRegistration>();
        var thrownException = new Exception("Failed to construct instance");
        using var serviceScope = container.BeginLifetimeScope();
        factoryRegistration.ConstructorExceptionCallback(serviceScope, thrownException);

        Assert.Same(thrownException, capturedException);
        Assert.Same(serviceScope, capturedScope);
    }

    [Fact]
    public void RegisterServiceFabricSupport_StatelessFactoryDefaultConfigurationAction()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        var container = builder.Build();

        var factoryRegistration = (StatelessServiceFactoryRegistration)container.Resolve<IStatelessServiceFactoryRegistration>();
        Assert.NotNull(factoryRegistration.ConfigurationAction);
    }

    [Fact]
    public void RegisterServiceFabricSupport_StatelessFactoryDefaultConstructorExceptionCallback()
    {
        var builder = new ContainerBuilder();
        builder.RegisterServiceFabricSupport();
        var container = builder.Build();

        var factoryRegistration = (StatelessServiceFactoryRegistration)container.Resolve<IStatelessServiceFactoryRegistration>();
        Assert.NotNull(factoryRegistration.ConstructorExceptionCallback);
    }

    [Fact]
    public void RegisterServiceFabricSupport_StatelessFactoryProvidedConfigurationAction()
    {
        var builder = new ContainerBuilder();
        var invoked = false;
        builder.RegisterServiceFabricSupport(options => options.ConfigureScope = _ => invoked = true);
        var container = builder.Build();

        var factoryRegistration = (StatelessServiceFactoryRegistration)container.Resolve<IStatelessServiceFactoryRegistration>();
        factoryRegistration.ConfigurationAction(new ContainerBuilder());

        Assert.True(invoked);
    }

    [Fact]
    public void RegisterServiceFabricSupport_StatelessFactoryProvidedConstructorExceptionCallback()
    {
        var builder = new ContainerBuilder();
        Exception? capturedException = null;
        ILifetimeScope? capturedScope = null;
        void ConstructorExceptionCallback(ILifetimeScope scope, Exception ex)
        {
            capturedScope = scope;
            capturedException = ex;
        }

        builder.RegisterServiceFabricSupport(options => options.OnConstructorException = ConstructorExceptionCallback);
        var container = builder.Build();

        var factoryRegistration = (StatelessServiceFactoryRegistration)container.Resolve<IStatelessServiceFactoryRegistration>();
        var thrownException = new Exception("Failed to construct instance");
        using var serviceScope = container.BeginLifetimeScope();
        factoryRegistration.ConstructorExceptionCallback(serviceScope, thrownException);

        Assert.Same(thrownException, capturedException);
        Assert.Same(serviceScope, capturedScope);
    }

    public class StatelessService1 : StatelessService
    {
        public StatelessService1(StatelessServiceContext serviceContext)
            : base(serviceContext)
        {
        }
    }
}
