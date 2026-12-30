// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Options for the Service Fabric integration, set through
/// <see cref="RegistrationExtensions.RegisterServiceFabricSupport(ContainerBuilder, Action{ServiceFabricOptions})"/>.
/// </summary>
public sealed class ServiceFabricOptions
{
    /// <summary>
    /// Gets or sets a callback that adds registrations to every service and actor service replica's lifetime scope.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The callback runs after the Service Fabric context objects are registered, so its registrations
    /// can depend on <see cref="System.Fabric.ServiceContext"/>. A <c>configurationAction</c> passed when
    /// registering a service or actor runs after it, for that registration's scopes only.
    /// </para>
    /// </remarks>
    public Action<ContainerBuilder>? ConfigureScope
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets a callback invoked when a service or actor can't be resolved.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The callback receives the lifetime scope created for the service or actor, so it can resolve a
    /// logger, and the exception. The scope is disposed and the exception rethrown after it returns.
    /// </para>
    /// </remarks>
    public Action<ILifetimeScope, Exception>? OnConstructorException
    {
        get;
        set;
    }
}
