// File: GameStateService.Atlas.cs
// Purpose: Synchronized atlas exploration that charges money and claims prizes.
// Part of: Elemental Synthesis - Game Specification

using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

public partial class GameStateService
{
    /// <summary>
    /// Explores a revealed atlas node adjacent to an explored node. The distance
    /// cost is deducted and a money prize is added to the balance; prize kinds
    /// without an implemented effect are claimed but granted nothing yet.
    /// </summary>
    /// <param name="position">The node coordinate.</param>
    /// <param name="cost">Money charged for the exploration.</param>
    /// <param name="prize">The claimed prize, or null for the origin.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the node was explored.</returns>
    public bool TryExploreAtlasNode(
        (int X, int Y) position,
        out double cost,
        out AtlasPrize? prize,
        out string? error)
    {
        cost = 0;
        prize = null;
        error = null;

        lock (_syncRoot)
        {
            if (!Atlas.CanExplore(position.X, position.Y, out error))
            {
                return false;
            }

            var surveyor = PowerUps.FindActive(PowerUpType.SurveyorsCharter);
            var baseCost = Atlas.GetExploreCost(position.X, position.Y);
            cost = surveyor is not null ? baseCost * 0.5 : baseCost;
            if (Money < cost)
            {
                error = $"Not enough money: {cost:F0} required to explore ({position.X}, {position.Y}).";
                return false;
            }

            var node = Atlas.Explore(position.X, position.Y);
            Money -= cost;
            prize = node.Prize;
            if (prize is { Type: AtlasPrizeType.Money })
            {
                Money += prize.Money;
            }
            else if (prize is { Type: AtlasPrizeType.PowerUp }
                && PowerUpPayloads.TryDecodeDetail(prize.Detail, out var item))
            {
                PowerUps.Owned.Add(item);
            }

            if (surveyor is not null)
            {
                PowerUps.ConsumeCharge(surveyor);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
