// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Autofac.Core;
using Autofac.Core.Lifetime;
using Microsoft.ServiceFabric.Data;
using Microsoft.ServiceFabric.Services.Runtime;
using Test.Scenario.InternalsVisible;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class AutofacServiceExtensionsTests
{
    [Fact]
    public async Task RegisterStatefulService_CalledFromModuleLoad()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(new StatefulServiceModule());
        var factoryMock = Substitute.For<IStatefulServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<StatefulService1>();
        await factoryMock.Received(1).RegisterStatefulServiceFactoryAsync<StatefulService1>(container, "serviceTypeName", null, null, token);
    }

    [Fact]
    public async Task RegisterStatefulService_ConfigurationAction()
    {
        var builder = new ContainerBuilder();
        Action<ContainerBuilder> configurationAction = _ => { };
        builder.RegisterStatefulService<StatefulService1>("ServiceType", configurationAction: configurationAction);
        var factoryMock = Substitute.For<IStatefulServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterStatefulServiceFactoryAsync<StatefulService1>(container, "ServiceType", null, configurationAction, token);
    }

    [Fact]
    public async Task RegisterStatefulService_DefaultArguments()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<StatefulService1>("ServiceType");
        var factoryMock = Substitute.For<IStatefulServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterStatefulServiceFactoryAsync<StatefulService1>(container, "ServiceType", null, null, token);
    }

    [Fact]
    public void RegisterStatefulService_EmptyServiceTypeName()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(
            () => builder.RegisterStatefulService<StatefulService1>(string.Empty));

        Assert.Equal("serviceTypeName", exception.ParamName);
    }

    [Fact]
    public void RegisterStatefulService_ExternallyOwned()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<StatefulService1>("serviceTypeName").ExternallyOwned();
        var factoryMock = Substitute.For<IStatefulServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(StatefulService1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatefulService_InstancePerDependency()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<StatefulService1>("serviceTypeName").InstancePerDependency();
        var factoryMock = Substitute.For<IStatefulServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(StatefulService1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatefulService_InternalsVisibleServiceType()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<InternalsVisibleStatefulService>("ServiceType");
        builder.RegisterInstance(Substitute.For<IStatefulServiceFactoryRegistration>());

        var container = builder.Build();

        container.AssertRegistered<InternalsVisibleStatefulService>();
    }

    [Fact]
    public void RegisterStatefulService_LifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        const string LifetimeScopeTag = "Tag";
        builder.RegisterStatefulService<StatefulService1>("ServiceType", LifetimeScopeTag);
        builder.RegisterInstance(Substitute.For<IStatefulServiceFactoryRegistration>());

        var container = builder.Build();

        container.AssertSharing<StatefulService1>(InstanceSharing.Shared);
        container.AssertLifetime<StatefulService1, MatchingScopeLifetime>();
        container.AssertOwnership<StatefulService1>(InstanceOwnership.OwnedByLifetimeScope);

        var lifetime = (MatchingScopeLifetime)container.RegistrationFor<StatefulService1>().Lifetime;
        Assert.Contains(LifetimeScopeTag, lifetime.TagsToMatch);
    }

    [Fact]
    public async Task RegisterStatefulService_LifetimeScopeTagFactoryCallback()
    {
        var builder = new ContainerBuilder();
        const string LifetimeScopeTag = "CustomTag";
        builder.RegisterStatefulService<StatefulService1>("ServiceType", LifetimeScopeTag);
        var factoryMock = Substitute.For<IStatefulServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<StatefulService1>();
        await factoryMock.Received(1).RegisterStatefulServiceFactoryAsync<StatefulService1>(container, "ServiceType", LifetimeScopeTag, null, token);
    }

    [Fact]
    public async Task RegisterStatefulService_MultipleRegistrationsWithConfigurationActions()
    {
        var builder = new ContainerBuilder();
        Action<ContainerBuilder> configurationAction1 = _ => { };
        Action<ContainerBuilder> configurationAction2 = _ => { };
        builder.RegisterStatefulService<StatefulService1>("ServiceType1", configurationAction: configurationAction1);
        builder.RegisterStatefulService<StatefulService2>("ServiceType2", configurationAction: configurationAction2);
        var factoryMock = Substitute.For<IStatefulServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterStatefulServiceFactoryAsync<StatefulService1>(container, "ServiceType1", null, configurationAction1, token);
        await factoryMock.Received(1).RegisterStatefulServiceFactoryAsync<StatefulService2>(container, "ServiceType2", null, configurationAction2, token);
    }

    [Fact]
    public void RegisterStatefulService_NoLifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<StatefulService1>("ServiceType");
        builder.RegisterInstance(Substitute.For<IStatefulServiceFactoryRegistration>());

        var container = builder.Build();

        container.AssertSharing<StatefulService1>(InstanceSharing.Shared);
        container.AssertLifetime<StatefulService1, MatchingScopeLifetime>();
        container.AssertOwnership<StatefulService1>(InstanceOwnership.OwnedByLifetimeScope);

        var lifetime = (MatchingScopeLifetime)container.RegistrationFor<StatefulService1>().Lifetime;
        Assert.Contains(Constants.DefaultLifetimeScopeTag, lifetime.TagsToMatch);
    }

    [Fact]
    public void RegisterStatefulService_NonPublicType()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(
            () => builder.RegisterStatefulService<InternalStatefulService>("ServiceType"));

        Assert.Equal(typeof(InternalStatefulService).GetInvalidProxyTypeErrorMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatefulService_NullBuilder()
    {
        var exception = Assert.Throws<ArgumentNullException>(
                () => AutofacServiceExtensions.RegisterStatefulService<StatefulService1>(null!, "ServiceType"));

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void RegisterStatefulService_NullServiceTypeName()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(
            () => builder.RegisterStatefulService<StatefulService1>(null!));

        Assert.Equal("serviceTypeName", exception.ParamName);
    }

    [Fact]
    public void RegisterStatefulService_ProvidedType()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<StatefulService1>("ServiceType");
        builder.RegisterInstance(Substitute.For<IStatefulServiceFactoryRegistration>());

        var container = builder.Build();

        container.AssertRegistered<StatefulService1>();
    }

    [Fact]
    public void RegisterStatefulService_SealedType()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(
            () => builder.RegisterStatefulService<SealedStatefulService>("ServiceType"));

        Assert.Equal(typeof(SealedStatefulService).GetInvalidProxyTypeErrorMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatefulService_SingleInstance()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<StatefulService1>("serviceTypeName").SingleInstance();
        var factoryMock = Substitute.For<IStatefulServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(StatefulService1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatefulService_WithServiceFabricSupport()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<StatefulService1>("ServiceType");
        builder.RegisterServiceFabricSupport();
        builder.RegisterInstance(Substitute.For<IStatefulServiceFactoryRegistration>());

        var container = builder.Build();

        var registration = container.RegistrationFor<StatefulService1>();
        const string MetadataKey = "Autofac.Extras.DynamicProxy.RegistrationExtensions.InterceptorsPropertyName";
        var interceptorServices = registration.Metadata[MetadataKey] as IEnumerable<Service>;
        Assert.NotNull(interceptorServices);
        Assert.Contains(new TypedService(typeof(ServiceInterceptor)), interceptorServices);
    }

    [Fact]
    public void RegisterStatefulService_WithoutServiceFabricSupport()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatefulService<StatefulService1>("ServiceType");
        builder.RegisterInstance(Substitute.For<IStatefulServiceFactoryRegistration>());

        using var container = builder.Build();

        Assert.Single(container.Resolve<IEnumerable<IStatefulServiceFactoryRegistration>>().OfType<StatefulServiceFactoryRegistration>());
    }

    [Fact]
    public async Task RegisterStatelessService_CalledFromModuleLoad()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(new StatelessServiceModule());
        var factoryMock = Substitute.For<IStatelessServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<StatelessService1>();
        await factoryMock.Received(1).RegisterStatelessServiceFactoryAsync<StatelessService1>(container, "serviceTypeName", null, null, token);
    }

    [Fact]
    public async Task RegisterStatelessService_ConfigurationAction()
    {
        var builder = new ContainerBuilder();
        Action<ContainerBuilder> configurationAction = _ => { };
        builder.RegisterStatelessService<StatelessService1>("ServiceType", configurationAction: configurationAction);
        var factoryMock = Substitute.For<IStatelessServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterStatelessServiceFactoryAsync<StatelessService1>(container, "ServiceType", null, configurationAction, token);
    }

    [Fact]
    public async Task RegisterStatelessService_DefaultArguments()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<StatelessService1>("ServiceType");
        var factoryMock = Substitute.For<IStatelessServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterStatelessServiceFactoryAsync<StatelessService1>(container, "ServiceType", null, null, token);
    }

    [Fact]
    public void RegisterStatelessService_EmptyServiceTypeName()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(
            () => builder.RegisterStatelessService<StatelessService1>(string.Empty));

        Assert.Equal("serviceTypeName", exception.ParamName);
    }

    [Fact]
    public void RegisterStatelessService_ExternallyOwned()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<StatelessService1>("serviceTypeName").ExternallyOwned();
        var factoryMock = Substitute.For<IStatelessServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(StatelessService1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatelessService_InstancePerDependency()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<StatelessService1>("serviceTypeName").InstancePerDependency();
        var factoryMock = Substitute.For<IStatelessServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(StatelessService1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatelessService_InternalsVisibleServiceType()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<InternalsVisibleStatelessService>("ServiceType");
        builder.RegisterInstance(Substitute.For<IStatelessServiceFactoryRegistration>());

        var container = builder.Build();

        container.AssertRegistered<InternalsVisibleStatelessService>();
    }

    [Fact]
    public void RegisterStatelessService_LifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        const string LifetimeScopeTag = "Tag";
        builder.RegisterStatelessService<StatelessService1>("ServiceType", LifetimeScopeTag);
        builder.RegisterInstance(Substitute.For<IStatelessServiceFactoryRegistration>());

        var container = builder.Build();

        container.AssertSharing<StatelessService1>(InstanceSharing.Shared);
        container.AssertLifetime<StatelessService1, MatchingScopeLifetime>();
        container.AssertOwnership<StatelessService1>(InstanceOwnership.OwnedByLifetimeScope);

        var lifetime = (MatchingScopeLifetime)container.RegistrationFor<StatelessService1>().Lifetime;
        Assert.Contains(LifetimeScopeTag, lifetime.TagsToMatch);
    }

    [Fact]
    public async Task RegisterStatelessService_LifetimeScopeTagFactoryCallback()
    {
        var builder = new ContainerBuilder();
        const string LifetimeScopeTag = "CustomTag";
        builder.RegisterStatelessService<StatelessService1>("ServiceType", LifetimeScopeTag);
        var factoryMock = Substitute.For<IStatelessServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        container.AssertRegistered<StatelessService1>();
        await factoryMock.Received(1).RegisterStatelessServiceFactoryAsync<StatelessService1>(container, "ServiceType", LifetimeScopeTag, null, token);
    }

    [Fact]
    public async Task RegisterStatelessService_MultipleRegistrationsWithConfigurationActions()
    {
        var builder = new ContainerBuilder();
        Action<ContainerBuilder> configurationAction1 = _ => { };
        Action<ContainerBuilder> configurationAction2 = _ => { };
        builder.RegisterStatelessService<StatelessService1>("ServiceType1", configurationAction: configurationAction1);
        builder.RegisterStatelessService<StatelessService2>("ServiceType2", configurationAction: configurationAction2);
        var factoryMock = Substitute.For<IStatelessServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var container = builder.Build();
        var token = await container.RunUntilRegisteredAsync();

        await factoryMock.Received(1).RegisterStatelessServiceFactoryAsync<StatelessService1>(container, "ServiceType1", null, configurationAction1, token);
        await factoryMock.Received(1).RegisterStatelessServiceFactoryAsync<StatelessService2>(container, "ServiceType2", null, configurationAction2, token);
    }

    [Fact]
    public void RegisterStatelessService_NoLifetimeScopeTag()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<StatelessService1>("ServiceType");
        builder.RegisterInstance(Substitute.For<IStatelessServiceFactoryRegistration>());

        var container = builder.Build();

        container.AssertSharing<StatelessService1>(InstanceSharing.Shared);
        container.AssertLifetime<StatelessService1, MatchingScopeLifetime>();
        container.AssertOwnership<StatelessService1>(InstanceOwnership.OwnedByLifetimeScope);

        var lifetime = (MatchingScopeLifetime)container.RegistrationFor<StatelessService1>().Lifetime;
        Assert.Contains(Constants.DefaultLifetimeScopeTag, lifetime.TagsToMatch);
    }

    [Fact]
    public void RegisterStatelessService_NonPublicType()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(
            () => builder.RegisterStatelessService<InternalStatelessService>("ServiceType"));

        Assert.Equal(typeof(InternalStatelessService).GetInvalidProxyTypeErrorMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatelessService_NullBuilder()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => AutofacServiceExtensions.RegisterStatelessService<StatelessService1>(null!, "ServiceType"));

        Assert.Equal("builder", exception.ParamName);
    }

    [Fact]
    public void RegisterStatelessService_NullServiceTypeName()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(
            () => builder.RegisterStatelessService<StatelessService1>(null!));

        Assert.Equal("serviceTypeName", exception.ParamName);
    }

    [Fact]
    public void RegisterStatelessService_ProvidedType()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<StatelessService1>("ServiceType");
        builder.RegisterInstance(Substitute.For<IStatelessServiceFactoryRegistration>());

        var container = builder.Build();

        container.AssertRegistered<StatelessService1>();
    }

    [Fact]
    public void RegisterStatelessService_SealedType()
    {
        var builder = new ContainerBuilder();

        var exception = Assert.Throws<ArgumentException>(
            () => builder.RegisterStatelessService<SealedStatelessService>("ServiceType"));

        Assert.Equal(typeof(SealedStatelessService).GetInvalidProxyTypeErrorMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatelessService_SingleInstance()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<StatelessService1>("serviceTypeName").SingleInstance();
        var factoryMock = Substitute.For<IStatelessServiceFactoryRegistration>();
        builder.RegisterInstance(factoryMock);

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.Equal(typeof(StatelessService1).GetServiceNotRegisteredAsInstancePerLifetimeScopeMessage(), exception.Message);
    }

    [Fact]
    public void RegisterStatelessService_WithServiceFabricSupport()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<StatelessService1>("ServiceType");
        builder.RegisterServiceFabricSupport();
        builder.RegisterInstance(Substitute.For<IStatelessServiceFactoryRegistration>());

        var container = builder.Build();

        var registration = container.RegistrationFor<StatelessService1>();
        const string MetadataKey = "Autofac.Extras.DynamicProxy.RegistrationExtensions.InterceptorsPropertyName";
        var interceptorServices = registration.Metadata[MetadataKey] as IEnumerable<Service>;
        Assert.NotNull(interceptorServices);
        Assert.Contains(new TypedService(typeof(ServiceInterceptor)), interceptorServices);
    }

    [Fact]
    public void RegisterStatelessService_WithoutServiceFabricSupport()
    {
        var builder = new ContainerBuilder();
        builder.RegisterStatelessService<StatelessService1>("ServiceType");
        builder.RegisterInstance(Substitute.For<IStatelessServiceFactoryRegistration>());

        using var container = builder.Build();

        Assert.Single(container.Resolve<IEnumerable<IStatelessServiceFactoryRegistration>>().OfType<StatelessServiceFactoryRegistration>());
    }

    public class StatefulServiceModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterStatefulService<StatefulService1>("serviceTypeName");
        }
    }

    public class StatelessServiceModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterStatelessService<StatelessService1>("serviceTypeName");
        }
    }

    public class StatefulService1 : StatefulServiceBase
    {
        public StatefulService1(StatefulServiceContext serviceContext, IStateProviderReplica2 stateProviderReplica)
            : base(serviceContext, stateProviderReplica)
        {
        }
    }

    public class StatefulService2 : StatefulServiceBase
    {
        public StatefulService2(StatefulServiceContext serviceContext, IStateProviderReplica2 stateProviderReplica)
            : base(serviceContext, stateProviderReplica)
        {
        }
    }

    public sealed class SealedStatefulService : StatefulServiceBase
    {
        public SealedStatefulService(StatefulServiceContext serviceContext, IStateProviderReplica2 stateProviderReplica)
            : base(serviceContext, stateProviderReplica)
        {
        }
    }

    internal class InternalStatefulService : StatefulServiceBase
    {
        public InternalStatefulService(StatefulServiceContext serviceContext, IStateProviderReplica2 stateProviderReplica)
            : base(serviceContext, stateProviderReplica)
        {
        }
    }

    public class StatelessService1 : StatelessService
    {
        public StatelessService1(StatelessServiceContext serviceContext)
            : base(serviceContext)
        {
        }
    }

    public class StatelessService2 : StatelessService
    {
        public StatelessService2(StatelessServiceContext serviceContext)
            : base(serviceContext)
        {
        }
    }

    public sealed class SealedStatelessService : StatelessService
    {
        public SealedStatelessService(StatelessServiceContext serviceContext)
            : base(serviceContext)
        {
        }
    }

    internal class InternalStatelessService : StatelessService
    {
        public InternalStatelessService(StatelessServiceContext serviceContext)
            : base(serviceContext)
        {
        }
    }
}
