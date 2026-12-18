using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using TeamRevive.Downed;

namespace TeamRevive.Patches;

/// <summary>
/// 记录玩家打倒地队友时的意图伤害，并让 DamageResult.TotalDamage 返回这个值。
/// 只影响实际结算（timing=None）、玩家卡牌来源、目标已倒地的情况；
/// 不修改 UnblockedDamage，所以 HP/死亡/Overkill 行为不变。
/// </summary>
[HarmonyPatch(typeof(CreatureCmd), "GetDamageResults")]
internal static class DownedDamageReportPatch
{
    [HarmonyPostfix]
    private static void Postfix(
        Creature target, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing,
        ref DamageResults __result)
    {
        if (timing != DamagePreviewTiming.None) return;
        if (!RescueSource.IsRescuingDealer(dealer, target)) return;
        if (cardSource == null) return;

        var power = target.GetPower<DownedPower>();
        if (power == null || !power.IsDowned) return;

        int playerCount = target.CombatState?.Players.Count ?? 1;
        foreach (var result in __result.AllResults())
        {
            if (result != null && result.IntendedHpLoss > 0)
            {
                // 攻击附带灾厄要等于“缩放后的攻击数值”；
                // 直接灾厄牌不会经过这里，因此仍保持原值。
                DownedDamageReport.Mark(
                    result,
                    DownedRules.TeamScale(result.IntendedHpLoss, playerCount, TeamReviveSettings.EffectiveMultiplayerScaling));
            }
        }
    }
}

[HarmonyPatch(typeof(DamageResult), nameof(DamageResult.TotalDamage), MethodType.Getter)]
internal static class DamageResultReportedDamagePatch
{
    [HarmonyPostfix]
    private static void Postfix(DamageResult __instance, ref int __result)
    {
        if (DownedDamageReport.TryGet(__instance, out int reported) && reported > __result)
        {
            __result = reported;
        }
    }
}
