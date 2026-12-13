using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using RelicTrade.Trade;

namespace RelicTrade.Integration;

/// <summary>
/// Persist the trade count together with the game's own run save, and forget it when a brand-new
/// run starts. The count is written only when the game actually writes the run file, so a
/// save/load rolls it back to the same point as gold and relics.
/// </summary>
[HarmonyPatch(typeof(RunSaveManager), nameof(RunSaveManager.SaveRun),
    new[] { typeof(SerializableRun), typeof(bool) })]
internal static class RunSavePatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        TradeManager.OnRunSaved();
    }
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewSingleplayer))]
internal static class NewSingleplayerRunPatch
{
    [HarmonyPrefix]
    private static void Prefix(RunState state)
    {
        TradeManager.OnNewRun(state);
    }
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewMultiplayer))]
internal static class NewMultiplayerRunPatch
{
    [HarmonyPrefix]
    private static void Prefix(RunState state)
    {
        TradeManager.OnNewRun(state);
    }
}
