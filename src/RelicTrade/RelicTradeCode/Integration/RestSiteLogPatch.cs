using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using RelicTrade.Testing;

namespace RelicTrade.Integration;

[HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.BeginRestSite))]
internal static class RestSiteLogPatch
{
    [HarmonyPostfix]
    private static void Postfix(RestSiteSynchronizer __instance)
    {
        RestSiteTestLog.OnRestSiteBegin(__instance);
    }
}
