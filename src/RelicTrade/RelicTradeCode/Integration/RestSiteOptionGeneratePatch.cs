using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using RelicTrade.Testing;
using RelicTrade.Trade;
using RelicTrade.UI;

namespace RelicTrade.Integration;

[HarmonyPatch(typeof(RestSiteOption), nameof(RestSiteOption.Generate))]
internal static class RestSiteOptionGeneratePatch
{
    [HarmonyPostfix]
    private static void Postfix(Player player, List<RestSiteOption> __result)
    {
        if (player.RunState.Players.Count < 2) return;

        // A loaded save creates a new RunState; drop the stale trade count before the option
        // is built, so its description shows the reset price immediately.
        TradeManager.EnsureRunState();

        if (__result.Any(option => option is RelicTradeOption)) return;

        __result.Add(new RelicTradeOption(player));

        RestSiteTestLog.Event("rest_site_option_added", new
        {
            player = player.NetId,
            options = __result.Select(option => option.OptionId).ToArray()
        });
    }
}
