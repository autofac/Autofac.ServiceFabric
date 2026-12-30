// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// A service or actor type waiting to be registered with the Service Fabric runtime by
/// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/>.
/// </summary>
/// <remarks>
/// <para>
/// Two kinds of registration meet here. Each call to <see cref="AutofacServiceExtensions.RegisterStatelessService{TService}"/>,
/// <see cref="AutofacServiceExtensions.RegisterStatefulService{TService}"/>, or <see cref="AutofacActorExtensions.RegisterActor{TActor}"/>
/// registers the type with Autofac, and also adds one of these to the container as an Autofac registration of its own.
/// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/> resolves them all and calls <see cref="RegisterAsync"/>,
/// which registers the type with the Service Fabric runtime.
/// </para>
/// </remarks>
internal sealed class RuntimeRegistration
{
    private readonly Func<ILifetimeScope, CancellationToken, Task> _register;

    /// <summary>
    /// Initializes a new instance of the <see cref="RuntimeRegistration"/> class.
    /// </summary>
    /// <param name="register">
    /// Registers the type with the Service Fabric runtime, using a factory that resolves instances from the given lifetime scope.
    /// </param>
    public RuntimeRegistration(Func<ILifetimeScope, CancellationToken, Task> register)
    {
        _register = register;
    }

    /// <summary>
    /// Registers the type with the Service Fabric runtime.
    /// </summary>
    /// <param name="lifetimeScope">
    /// The lifetime scope that service and actor lifetime scopes begin from.
    /// </param>
    /// <param name="cancellationToken">
    /// The token that cancels registration with the Service Fabric runtime.
    /// </param>
    /// <returns>
    /// A task that completes when the Service Fabric runtime has accepted the type.
    /// </returns>
    public Task RegisterAsync(ILifetimeScope lifetimeScope, CancellationToken cancellationToken)
    {
        return _register(lifetimeScope, cancellationToken);
    }
}
