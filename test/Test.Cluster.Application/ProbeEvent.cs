// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Test.Cluster.Application;

/// <summary>
/// A lifetime event.
/// </summary>
/// <param name="Kind">What happened.</param>
/// <param name="Id">The instance it happened to.</param>
/// <param name="Service">The service whose context the instance belongs to.</param>
/// <param name="ContextId">The context dependency the instance used, if any.</param>
/// <param name="ContextDisposed">Whether that context dependency had been disposed.</param>
public sealed record ProbeEvent(string Kind, int Id, string Service, int? ContextId = null, bool ContextDisposed = false);
