using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using TeamRevive.Downed;

namespace TeamRevive.Patches;

/// <summary>
/// 只放行"能指定单个目标"的牌指向倒地队友；全体/随机牌本来就没有目标选择，不会经过这里。
/// </summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.IsValidTarget))]
internal static class CardTargetPatch
{
    private static bool Prefix(CardModel __instance, Creature? target, ref bool __result)
    {
        if (target == null) return true;
        if (__instance.TargetType != TargetType.AnyEnemy) return true;

        var power = target.GetPower<DownedPower>();
        if (power == null || !power.IsDowned) return true;

        // 只放行“卡面含伤害/毒/灾厄”的牌；FEAR、纯 debuff、功能牌交给原版拒绝。
        if (!RescueCardEligibility.IsEligible(__instance)) return true;

        __result = true;
        return false;
    }
}
