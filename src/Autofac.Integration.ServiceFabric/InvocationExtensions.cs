// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Castle.DynamicProxy;

namespace Autofac.Integration.ServiceFabric;

/// <summary>
/// Extension methods for intercepted lifecycle methods.
/// </summary>
internal static class InvocationExtensions
{
    /// <summary>
    /// Disposes a lifetime scope once a proceeded invocation has finished.
    /// </summary>
    /// <param name="invocation">
    /// The invocation that has already proceeded.
    /// </param>
    /// <param name="lifetimeScope">
    /// The lifetime scope to dispose.
    /// </param>
    /// <remarks>
    /// <para>
    /// When the invocation returns a <see cref="Task"/>, the task the caller sees is
    /// replaced with one that disposes the scope after the original task completes,
    /// so dependencies stay usable while the method is still running.
    /// </para>
    /// </remarks>
    public static void DisposeScopeOnCompletion(this IInvocation invocation, ILifetimeScope lifetimeScope)
    {
        if (invocation.ReturnValue is Task task)
        {
            invocation.ReturnValue = DisposeScopeAfterAsync(task, lifetimeScope);
        }
        else
        {
            lifetimeScope.Dispose();
        }
    }

    private static async Task DisposeScopeAfterAsync(Task task, ILifetimeScope lifetimeScope)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        finally
        {
            await lifetimeScope.DisposeAsync().ConfigureAwait(false);
        }
    }
}
