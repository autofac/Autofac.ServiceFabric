// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.Serialization;

namespace Test.Cluster.Application;

/// <summary>
/// The instances an actor was given.
/// </summary>
[DataContract]
public sealed class ActorReport
{
    [DataMember]
    public int ActorDependencyId
    {
        get;
        set;
    }

    [DataMember]
    public int ContextId
    {
        get;
        set;
    }

    [DataMember]
    public int ActorServiceContextId
    {
        get;
        set;
    }
}
