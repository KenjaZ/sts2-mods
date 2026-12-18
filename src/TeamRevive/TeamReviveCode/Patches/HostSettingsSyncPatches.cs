using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using TeamRevive.Downed;

namespace TeamRevive.Patches;

[HarmonyPatch(typeof(StartRunLobby), "InitializeFromMessage")]
internal static class ResetHostSettingsOnJoinPatch
{
    private static void Prefix() => TeamReviveSettings.ResetHostSync();
}

[HarmonyPatch(typeof(StartRunLobby), "BeginRunForAllPlayers")]
internal static class BroadcastHostSettingsPatch
{
    private static void Prefix(StartRunLobby __instance)
    {
        if (__instance.NetService.Type != NetGameType.Host) return;

        var snapshot = TeamReviveSettings.BeginHostRunSync();
        var message = new HostSettingsMessage
        {
            SchemaVersion = 1,
            Enabled = snapshot.Enabled,
            LowerBoundOne = snapshot.LowerBoundOne,
            DecayPercent = snapshot.DecayPercent,
            MultiplayerScaling = snapshot.MultiplayerScaling,
            RevivePenaltyPercent = snapshot.RevivePenaltyPercent
        };

        if (!HostSettingsSync.Broadcast(__instance.NetService, message))
        {
            TeamReviveSettings.MarkHostSyncFailed();
        }
    }
}
