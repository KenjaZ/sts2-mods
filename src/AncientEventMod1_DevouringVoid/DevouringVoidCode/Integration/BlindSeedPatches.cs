using System.Collections.Generic;
using System.Linq;
using DevouringVoidMod.Models.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;

namespace DevouringVoidMod.Integration;

/// <summary>本地玩家/遗物持有者的查询（只影响本地玩家视角）。</summary>
internal static class BlindSeedLocal
{
    internal static bool IsActive(ICombatState? combatState)
    {
        try
        {
            var me = LocalContext.GetMe(combatState);
            return me is not null && me.Relics.OfType<BlindSeed>().Any();
        }
        catch
        {
            return false;
        }
    }

    internal static bool IsActiveInCurrentCombat()
    {
        try
        {
            return IsActive(CombatManager.Instance.DebugOnlyGetState());
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// 盲目之种 · 攻击无视格挡：
/// 给引擎的 CreatureCmd.Damage 核心重载加 prefix，把玩家"有 Move、非 Unpowered"的伤害（= 攻击牌伤害）
/// 追加 ValueProp.Unblockable。保留 Move，所以力量/虚弱等修正与 IsPoweredAttack() 语义不变。
/// 只改伤害的 ValueProp，不改数值；别的伤害（敌人、毒、遗物）不碰。
/// </summary>
[HarmonyPatch(typeof(CreatureCmd), "Damage", new[]
{
    typeof(PlayerChoiceContext),
    typeof(IEnumerable<DamageTargetData>),
    typeof(decimal),
    typeof(ValueProp),
    typeof(Creature),
    typeof(CardModel),
    typeof(CardPlay),
    typeof(ModifyDamageHookType),
})]
internal static class BlindSeedAttackUnblockablePatch
{
    private static void Prefix(Creature? dealer, ref ValueProp props)
    {
        if (dealer?.Player is null)
        {
            return;
        }

        if (!props.HasFlag(ValueProp.Move) || props.HasFlag(ValueProp.Unpowered))
        {
            return;
        }

        if (!dealer.Player.Relics.OfType<BlindSeed>().Any())
        {
            return;
        }

        props |= ValueProp.Unblockable;
    }
}

/// <summary>
/// 盲目之种 · 意图图标：本地玩家持有遗物时，把显示用的 intent 换成原版 UnknownIntent（问号）。
/// 只改显示，Monster.NextMove / 实际动作不变。
/// </summary>
[HarmonyPatch(typeof(NIntent), "UpdateIntent")]
internal static class BlindSeedIntentIconPatch
{
    private static void Prefix(ref AbstractIntent intent, Creature owner)
    {
        if (!owner.IsEnemy || !BlindSeedLocal.IsActive(owner.CombatState))
        {
            return;
        }

        intent = new UnknownIntent();
    }
}

/// <summary>盲目之种 · 意图悬停：本地玩家持有遗物时不显示意图说明。</summary>
[HarmonyPatch(typeof(NIntent), "OnHovered")]
internal static class BlindSeedIntentHoverPatch
{
    private static bool Prefix()
    {
        return !BlindSeedLocal.IsActiveInCurrentCombat();
    }
}

/// <summary>
/// 盲目之种 · 悬停敌人本体时的意图提示：Creature.HoverTips 里会先塞入真实意图的 hover tip，
/// 这里在本地玩家持有遗物时只保留 Power 的提示，避免从敌人悬停里漏出意图。
/// </summary>
[HarmonyPatch(typeof(Creature), "HoverTips", MethodType.Getter)]
internal static class BlindSeedCreatureHoverTipsPatch
{
    private static bool Prefix(Creature __instance, ref IEnumerable<IHoverTip> __result)
    {
        if (!__instance.IsMonster || !BlindSeedLocal.IsActive(__instance.CombatState))
        {
            return true;
        }

        var tips = new List<IHoverTip>();
        foreach (var power in __instance.Powers)
        {
            tips.AddRange(power.HoverTips);
        }

        __result = tips;
        return false;
    }
}
