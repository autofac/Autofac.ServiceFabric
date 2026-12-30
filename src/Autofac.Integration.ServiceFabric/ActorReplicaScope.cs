// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Microsoft.ServiceFabric.Actors;
using Microsoft.ServiceFabric.Actors.Runtime;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// The lifetime scope for one actor service replica, parent of its actors' lifetime scopes.
/// </summary>
/// <remarks>
/// <para>
/// Service Fabric keeps deactivating actors after the replica closes, so the scope can't be disposed at
/// close. It is disposed once the replica has closed and its last actor scope has ended, or at the deadline
/// passed to <see cref="Close"/>, since some actor scopes never end: Service Fabric doesn't deactivate an
/// actor whose activation failed, or one it discards after two calls race to create it.
/// </para>
/// </remarks>
internal sealed class ActorReplicaScope
{
    private readonly object _lock = new();

    private readonly HashSet<ILifetimeScope> _actorScopes = [];

    private bool _closed;

    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="ActorReplicaScope"/> class.
    /// </summary>
    /// <param name="parent">
    /// The parent of the replica's lifetime scope.
    /// </param>
    /// <param name="tag">
    /// The tag applied to the replica's lifetime scope.
    /// </param>
    /// <param name="configurationAction">
    /// Callback that adds registrations to the replica's lifetime scope.
    /// </param>
    public ActorReplicaScope(ILifetimeScope parent, object tag, Action<ContainerBuilder> configurationAction)
    {
        Scope = parent.BeginLifetimeScope(tag, builder =>
        {
            builder.RegisterInstance(this);
            configurationAction(builder);
        });
    }

    /// <summary>
    /// Gets the replica's lifetime scope.
    /// </summary>
    public ILifetimeScope Scope
    {
        get;
    }

    /// <summary>
    /// Resolves an actor from a new child lifetime scope.
    /// </summary>
    /// <typeparam name="TActor">
    /// The type of actor to resolve.
    /// </typeparam>
    /// <param name="actorService">
    /// The actor service hosting the actor.
    /// </param>
    /// <param name="actorId">
    /// The identity of the actor.
    /// </param>
    /// <param name="constructorExceptionCallback">
    /// Callback invoked if the actor can't be resolved.
    /// </param>
    /// <returns>
    /// The actor.
    /// </returns>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the replica's lifetime scope has been disposed.
    /// </exception>
    public TActor CreateActor<TActor>(
        ActorService actorService,
        ActorId actorId,
        Action<ILifetimeScope, Exception> constructorExceptionCallback)
        where TActor : ActorBase
    {
        ILifetimeScope actorScope;
        lock (_lock)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ActorReplicaScope));
            }

            actorScope = Scope.BeginLifetimeScope(Constants.ActorLifetimeScopeTag, builder =>
            {
                builder.RegisterInstance(actorService)
                    .As<ActorService>();
                builder.RegisterInstance(actorId)
                    .As<ActorId>();
            });

            // Added first, so the disposer releases it after everything the actor resolves.
            actorScope.Disposer.AddInstanceForAsyncDisposal(new ActorScopeLease(this, actorScope));
            _actorScopes.Add(actorScope);
        }

        return ServiceScopeResolver.ResolveOrDispose<TActor>(actorScope, constructorExceptionCallback);
    }

    /// <summary>
    /// Marks the replica closed, disposing its lifetime scope if no actor scopes remain.
    /// </summary>
    /// <param name="deadline">
    /// How long to wait for the remaining actor scopes before disposing them.
    /// </param>
    public void Close(TimeSpan deadline)
    {
        if (BeginClose(deadline))
        {
            Scope.Dispose();
        }
    }

    /// <summary>
    /// Marks the replica closed, disposing its lifetime scope if no actor scopes remain.
    /// </summary>
    /// <param name="deadline">
    /// How long to wait for the remaining actor scopes before disposing them.
    /// </param>
    /// <returns>
    /// A task that completes once the lifetime scope is disposed, or immediately if actor scopes remain.
    /// </returns>
    public async Task CloseAsync(TimeSpan deadline)
    {
        if (BeginClose(deadline))
        {
            await Scope.DisposeAsync().ConfigureAwait(false);
        }
    }

    private bool BeginClose(TimeSpan deadline)
    {
        lock (_lock)
        {
            if (_closed)
            {
                return false;
            }

            _closed = true;
            if (_actorScopes.Count == 0)
            {
                _disposed = true;
                return true;
            }
        }

        _ = DisposeAfterAsync(deadline);
        return false;
    }

    private async Task DisposeAfterAsync(TimeSpan deadline)
    {
        await Task.Delay(deadline).ConfigureAwait(false);

        ILifetimeScope[] remaining;
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            remaining = [.. _actorScopes];
        }

        try
        {
            // Releasing the last lease disposes the replica scope.
            foreach (var actorScope in remaining)
            {
                await actorScope.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            if (TryBeginDispose())
            {
                await Scope.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private bool Release(ILifetimeScope actorScope)
    {
        lock (_lock)
        {
            _actorScopes.Remove(actorScope);
            if (!_closed || _disposed || _actorScopes.Count > 0)
            {
                return false;
            }

            _disposed = true;
            return true;
        }
    }

    private bool TryBeginDispose()
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return false;
            }

            _disposed = true;
            return true;
        }
    }

    /// <summary>
    /// Releases an actor scope's hold on the replica scope when the actor scope is disposed.
    /// </summary>
    private sealed class ActorScopeLease : IDisposable, IAsyncDisposable
    {
        private readonly ActorReplicaScope _replica;

        private readonly ILifetimeScope _actorScope;

        public ActorScopeLease(ActorReplicaScope replica, ILifetimeScope actorScope)
        {
            _replica = replica;
            _actorScope = actorScope;
        }

        public void Dispose()
        {
            if (_replica.Release(_actorScope))
            {
                _replica.Scope.Dispose();
            }
        }

        public ValueTask DisposeAsync()
        {
            return _replica.Release(_actorScope) ? _replica.Scope.DisposeAsync() : default;
        }
    }
}
