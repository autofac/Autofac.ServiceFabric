// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Client;
using Microsoft.ServiceFabric.Services.Communication.AspNetCore;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Test.Cluster.Application;

/// <summary>
/// Lets the test script call actors and read the recorded lifetime events.
/// </summary>
public class WebService : StatelessService
{
    public WebService(StatelessServiceContext context)
        : base(context)
    {
    }

    protected override IEnumerable<ServiceInstanceListener> CreateServiceInstanceListeners()
    {
        return
        [
            new ServiceInstanceListener(serviceContext =>
                new KestrelCommunicationListener(serviceContext, "WebEndpoint", CreateWebApplication)),
        ];
    }

    private WebApplication CreateWebApplication(string url, AspNetCoreCommunicationListener listener)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost
            .UseKestrel()
            .UseServiceFabricIntegration(listener, ServiceFabricIntegrationOptions.None)
            .UseUrls(url);

        var app = builder.Build();
        var actorService = new Uri($"{Context.CodePackageActivationContext.ApplicationName}/ProbeActorService");
        app.MapGet("/actors/{id}", (long id) => ActorProxy.Create<IProbeActor>(new ActorId(id), actorService).ReportAsync());
        app.MapGet("/events", () => Probe.GetEvents());
        return app;
    }
}
