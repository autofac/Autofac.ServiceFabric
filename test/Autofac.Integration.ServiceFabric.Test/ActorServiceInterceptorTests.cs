// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Reflection;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;
using IInvocation = Castle.DynamicProxy.IInvocation;

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class ActorServiceInterceptorTests
{
    public interface ITestActor : IActor
    {
    }

    [Fact]
    public async Task Intercept_IncompleteCloseTask()
    {
        using var container = CreateContainer();
        var (replica, tracker) = CreateReplica(container);
        var close = new TaskCompletionSource();
        var invocation = CreateInvocation("OnCloseAsync", ActorTestFactory.CreateActorService<TestActor>());
        invocation.ReturnValue = close.Task;

        new ActorServiceInterceptor(replica).Intercept(invocation);

        invocation.Received(1).Proceed();
        Assert.False(tracker.IsDisposed);
        close.SetResult();
        await (Task)invocation.ReturnValue;
        Assert.True(tracker.IsDisposed);
    }

    [Fact]
    public void Intercept_OnAbortInvocation()
    {
        using var container = CreateContainer();
        var (replica, tracker) = CreateReplica(container);
        var invocation = CreateInvocation("OnAbort", ActorTestFactory.CreateActorService<TestActor>());

        new ActorServiceInterceptor(replica).Intercept(invocation);

        invocation.Received(1).Proceed();
        Assert.True(tracker.IsDisposed);
    }

    [Fact]
    public async Task Intercept_OnAbortWithActiveActor()
    {
        using var container = CreateContainer();
        var (replica, tracker) = CreateReplica(container);
        var settings = new ActorServiceSettings
        {
            ActorGarbageCollectionSettings = new ActorGarbageCollectionSettings(1, 1),
        };
        var actorService = ActorTestFactory.CreateActorService<TestActor>(settings);
        replica.CreateActor<TestActor>(actorService, new ActorId(1), (_, _) => { });
        var ending = replica.Scope.WhenEndingAsync();

        new ActorServiceInterceptor(replica).Intercept(CreateInvocation("OnAbort", actorService));

        Assert.False(tracker.IsDisposed);
        await ending;
        Assert.True(tracker.IsDisposed);
    }

    [Fact]
    public void Intercept_OtherInvocation()
    {
        using var container = CreateContainer();
        var (replica, tracker) = CreateReplica(container);
        var invocation = CreateInvocation("OnChangeRoleAsync", ActorTestFactory.CreateActorService<TestActor>());
        invocation.ReturnValue = Task.CompletedTask;

        new ActorServiceInterceptor(replica).Intercept(invocation);

        invocation.Received(1).Proceed();
        Assert.Same(Task.CompletedTask, invocation.ReturnValue);
        Assert.False(tracker.IsDisposed);
    }

    private static IInvocation CreateInvocation(string methodName, ActorService actorService)
    {
        var method = Substitute.For<MethodInfo>();
        method.Name.Returns(methodName);

        var invocation = Substitute.For<IInvocation>();
        invocation.Method.Returns(method);
        invocation.Proxy.Returns(actorService);
        return invocation;
    }

    private static IContainer CreateContainer()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<DisposeTracker>().InstancePerServiceContext();
        builder.RegisterType<TestActor>().InstancePerActor();
        return builder.Build();
    }

    private static (ActorReplicaScope Replica, DisposeTracker Tracker) CreateReplica(IContainer container)
    {
        var replica = new ActorReplicaScope(container, "ServiceFabric", _ => { });
        return (replica, replica.Scope.Resolve<DisposeTracker>());
    }

    public class TestActor : Actor, ITestActor
    {
        public TestActor(ActorService actorService, ActorId actorId)
            : base(actorService, actorId)
        {
        }
    }
}
