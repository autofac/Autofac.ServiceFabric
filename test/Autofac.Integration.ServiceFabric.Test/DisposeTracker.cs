// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.ServiceFabric.Test;

public sealed class DisposeTracker : IDisposable
{
    private readonly TaskCompletionSource _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool IsDisposed
    {
        get;
        private set;
    }

    public Task WhenDisposed => _disposed.Task.WaitAsync(TimeSpan.FromSeconds(10));

    public void Dispose()
    {
        IsDisposed = true;
        _disposed.TrySetResult();
    }
}
