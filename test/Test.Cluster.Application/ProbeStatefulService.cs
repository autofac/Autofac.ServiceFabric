// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Fabric;
using Microsoft.ServiceFabric.Services.Runtime;

namespace Test.Cluster.Application;

public class ProbeStatefulService : StatefulService
{
    public ProbeStatefulService(StatefulServiceContext context, ContextDependency dependency)
        : base(context)
    {
        Dependency = dependency;
    }

    public ContextDependency Dependency
    {
        get;
    }
}
