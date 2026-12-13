using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace RelicTrade.Trade;

/// <summary>
/// v5 trade eligibility. The final post-trade duplicate check lives in TradeManager,
/// not here: two players may legitimately swap the same relic for pickup effects.
/// </summary>
internal static class TradeEligibility
{
    public static bool IsTradable(RelicModel relic)
    {
        if (relic.Rarity == RelicRarity.None) return false;
        if (relic.IsMelted) return false;
        if (relic.IsUsedUp) return false;
        if (relic.SpawnsPets) return false;
        if (relic.IsStackable) return false;
        return true;
    }

    public static bool HasTradableRelic(Player player)
        => player.Relics.Any(IsTradable);

    public static bool CanOpen(Player player)
    {
        var runState = player.RunState;
        if (runState == null || runState.Players.Count < 2) return false;
        if (!HasTradableRelic(player)) return false;

        foreach (var other in runState.Players)
        {
            if (ReferenceEquals(other, player)) continue;
            if (HasTradableRelic(other)) return true;
        }

        return false;
    }

    public static IEnumerable<Player> EligiblePartners(Player player)
    {
        var runState = player.RunState;
        if (runState == null) yield break;

        foreach (var other in runState.Players)
        {
            if (ReferenceEquals(other, player)) continue;
            if (HasTradableRelic(other)) yield return other;
        }
    }
}
