// File: NoopJsRuntime.cs
// Purpose: Minimal IJSRuntime for tests that render components with JS interop.
// Part of: Elemental Synthesis - Game Specification

using Microsoft.JSInterop;

namespace ElementalSynthesis.Web.Tests;

internal sealed class NoopJsRuntime : IJSRuntime
{
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        ValueTask.FromResult(default(TValue)!);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        ValueTask.FromResult(default(TValue)!);
}
