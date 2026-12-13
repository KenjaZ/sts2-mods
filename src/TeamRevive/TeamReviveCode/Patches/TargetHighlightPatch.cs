using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using TeamRevive.Downed;

namespace TeamRevive.Patches;

/// <summary>
/// 指向高亮/箭头在 <see cref="NTargetManager"/> 里单独判一次目标合法性，且只认“对面阵营”。
/// 这里让 AnyEnemy 的“救援牌”也能把倒地队友当作可指向目标，否则会出现“能打出但没有边框”。
/// </summary>
[HarmonyPatch(typeof(NTargetManager), "AllowedToTargetCreature")]
internal static class TargetHighlightPatch
{
    private static readonly FieldInfo? CurrentCardPlayField =
        AccessTools.Field(typeof(NPlayerHand), "_currentCardPlay");

    private static bool Prefix(NTargetManager __instance, Creature creature, ref bool __result)
    {
        if (creature == null) return true;

        var power = creature.GetPower<DownedPower>();
        if (power == null || !power.IsDowned) return true;

        // 只补 AnyEnemy 这一种：我们的卡牌补丁也只放行这种单体指定牌。
        var type = Traverse.Create(__instance).Field("_validTargetsType").GetValue<TargetType>();
        if (type != TargetType.AnyEnemy) return true;

        // 高亮必须和 CardTargetPatch 用同一套白名单；否则 FEAR 会亮但打不出。
        // 如果当前拿不到卡牌对象（例如非卡牌指向路径），退回原来的 AnyEnemy 放行逻辑，
        // 避免把正常攻击牌的高亮一起弄丢；实际出牌仍由 CardTargetPatch 拒绝。
        var currentCard = GetCurrentCard();
        if (currentCard != null && !RescueCardEligibility.IsEligible(currentCard)) return true;

        __result = true;
        return false;
    }

    private static CardModel? GetCurrentCard()
    {
        try
        {
            if (NPlayerHand.Instance is not { } hand) return null;
            if (CurrentCardPlayField?.GetValue(hand) is not NCardPlay play) return null;
            return play.Holder?.CardModel;
        }
        catch
        {
            return null;
        }
    }
}
