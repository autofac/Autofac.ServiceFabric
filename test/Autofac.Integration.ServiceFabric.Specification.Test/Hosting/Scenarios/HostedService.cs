// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Autofac.Integration.ServiceFabric.Specification.Test.Hosting.Scenarios;

public class HostedService : StatelessService
{
    public HostedService(StatelessServiceContext serviceContext)
        : base(serviceContext)
    {
    }
}
