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
    public static void DisposeScopeOnCompletion(this IInvocation invocation, ILifetimeScope lifetimeScope)
    {
        invocation.RunOnCompletion(lifetimeScope.Dispose, () => lifetimeScope.DisposeAsync().AsTask());
    }

    /// <summary>
    /// Runs a callback once a proceeded invocation has finished.
    /// </summary>
    /// <param name="invocation">
    /// The invocation that has already proceeded.
    /// </param>
    /// <param name="callback">
    /// The callback to run when the invocation doesn't return a <see cref="Task"/>.
    /// </param>
    /// <param name="asyncCallback">
    /// The callback to run when the invocation returns a <see cref="Task"/>.
    /// </param>
    /// <remarks>
    /// <para>
    /// When the invocation returns a <see cref="Task"/>, the task the caller sees is replaced with one that
    /// runs the callback after the original task completes, so dependencies stay usable while the method is
    /// still running.
    /// </para>
    /// </remarks>
    public static void RunOnCompletion(this IInvocation invocation, Action callback, Func<Task> asyncCallback)
    {
        if (invocation.ReturnValue is Task task)
        {
            invocation.ReturnValue = RunAfterAsync(task, asyncCallback);
        }
        else
        {
            callback();
        }
    }

    private static async Task RunAfterAsync(Task task, Func<Task> asyncCallback)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        finally
        {
            await asyncCallback().ConfigureAwait(false);
        }
    }
}
