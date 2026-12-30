// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Constants used in working with Autofac and Service Fabric.
/// </summary>
internal static class Constants
{
    /// <summary>
    /// The tag of the lifetime scope for each service or actor service replica.
    /// </summary>
    internal const string DefaultLifetimeScopeTag = "ServiceFabric";

    /// <summary>
    /// The tag of the lifetime scope for each actor, a child of its actor service replica's scope.
    /// </summary>
    internal const string ActorLifetimeScopeTag = "ServiceFabricActor";
}
