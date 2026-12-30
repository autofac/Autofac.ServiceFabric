// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// A service or actor type waiting to be registered with the Service Fabric runtime by
/// <see cref="LifetimeScopeExtensions.RunServiceFabricAsync"/>.
/// </summary>
internal sealed class RuntimeRegistration
{
    private readonly Func<ILifetimeScope, CancellationToken, Task> _register;

    /// <summary>
    /// Initializes a new instance of the <see cref="RuntimeRegistration"/> class.
    /// </summary>
    /// <param name="register">
    /// Registers the type with the runtime, creating instances from the given lifetime scope.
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
    /// The token that cancels registration.
    /// </param>
    /// <returns>
    /// A task that completes when the runtime has registered the type.
    /// </returns>
    public Task RegisterAsync(ILifetimeScope lifetimeScope, CancellationToken cancellationToken)
    {
        return _register(lifetimeScope, cancellationToken);
    }
}
