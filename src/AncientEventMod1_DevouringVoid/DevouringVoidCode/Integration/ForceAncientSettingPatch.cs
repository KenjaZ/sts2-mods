using System;
using DevouringVoidMod.Models.Ancients;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;

namespace DevouringVoidMod.Integration;

/// <summary>
/// 正式功能开关：RitsuLib 设置页开启「强制第三层出现噬灭虚空」时，
/// 在 ActModel.GenerateRooms 之后直接把第三幕的 Ancient 固定为噬灭虚空。
/// 房间（含各幕 Ancient）是开新局时一次性生成的，所以只对新开局生效。
/// </summary>
[HarmonyPatch(typeof(ActModel), "GenerateRooms", new[]
{
    typeof(Rng),
    typeof(UnlockState),
    typeof(bool),
    typeof(bool),
})]
internal static class ForceAncientSettingPatch
{
    private static void Postfix(ActModel __instance)
    {
        if (!DevouringVoidSettings.ShouldForceAct3Ancient || __instance.Index != 2)
        {
            return;
        }

        try
        {
            __instance.GetRoomsDebug().Ancient = ModelDb.AncientEvent<DevouringVoid>();
        }
        catch (Exception)
        {
        }
    }
}

[HarmonyPatch(typeof(StartRunLobby), "InitializeFromMessage")]
internal static class ResetHostSyncOnJoinPatch
{
    private static void Prefix()
    {
        // 新大厅先清掉上一次同步值；本次主机广播会在 BeginRun 前重新写入。
        DevouringVoidSettings.ResetHostSync();
    }
}

[HarmonyPatch(typeof(StartRunLobby), "BeginRunForAllPlayers")]
internal static class BroadcastHostForcePatch
{
    private static void Prefix(StartRunLobby __instance)
    {
        if (__instance.NetService.Type != NetGameType.Host)
        {
            return;
        }

        DevouringVoidSettings.BeginHostRunSync();
        if (!ForceAncientHostSync.BroadcastHostForce(
                __instance.NetService,
                DevouringVoidSettings.ForceAct3Ancient,
                DevouringVoidSettings.ForceSecondUnknownEvent))
        {
            DevouringVoidSettings.MarkHostSyncFailed();
        }
    }
}
