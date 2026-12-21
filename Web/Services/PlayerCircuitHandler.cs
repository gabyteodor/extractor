// File: PlayerCircuitHandler.cs
// Purpose: Starts and ends the per-circuit player session with the circuit lifetime.
// Part of: Elemental Synthesis - Game Specification

using Microsoft.AspNetCore.Components.Server.Circuits;

namespace ElementalSynthesis.Web.Services;

/// <summary>
/// Binds <see cref="PlayerSession"/> to the lifetime of one Blazor circuit.
/// </summary>
public sealed class PlayerCircuitHandler : CircuitHandler
{
    private readonly PlayerSession _session;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public PlayerCircuitHandler(PlayerSession session)
    {
        _session = session;
    }

    /// <inheritdoc />
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken) =>
        _session.StartAsync(circuit.Id);

    /// <inheritdoc />
    public override async Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken) =>
        await _session.DisposeAsync();
}
