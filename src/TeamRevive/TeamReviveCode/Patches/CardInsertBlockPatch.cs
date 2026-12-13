using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using TeamRevive.Diagnostics;
using TeamRevive.Downed;

namespace TeamRevive.Patches;

/// <summary>
/// 濒死期间拒绝“新牌”进入该玩家的战斗牌堆/手牌。
///
/// 只拦 <see cref="CardPileCmd.Add(IEnumerable{CardModel}, CardPile, CardPilePosition, AbstractModel, bool, bool)"/>：
/// - 新生成的牌（<see cref="CardModel.Pile"/> 为 null）；
/// - 任何来源变化（队友/怪物把牌塞给该玩家）；
/// - 任何进入手牌的操作（倒地者不该再拿到手牌）。
///
/// 同一玩家牌堆之间的移动（正常抽牌、回合结束手牌进弃牌堆、已有牌被 Exhaust）不拦，
/// 所以不会像之前的 Exhaust 方案那样误烧玩家自己的牌。
/// </summary>
[HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Add), new[]
{
    typeof(IEnumerable<CardModel>), typeof(CardPile), typeof(CardPilePosition),
    typeof(AbstractModel), typeof(bool), typeof(bool)
})]
internal static class CardInsertBlockPatch
{
    private static bool Prefix(
        IEnumerable<CardModel> cards,
        CardPile newPile,
        bool isChangingOwners,
        ref Task<IReadOnlyList<CardPileAddResult>> __result)
    {
        if (!TeamReviveSettings.Enabled) return true;
        if (cards == null || newPile == null || !newPile.IsCombatPile) return true;

        var list = cards as IReadOnlyList<CardModel> ?? cards.ToList();
        if (list.Count == 0) return true;

        var owner = list[0].Owner;
        if (owner == null || !DownedService.IsDowned(owner)) return true;

        // 混合 owner 的调用交给原版去抛错，不在这里处理。
        if (list.Any(c => c.Owner != owner)) return true;

        bool block = newPile.Type == PileType.Hand
                     || isChangingOwners
                     || list.Any(c => c.Pile == null);

        if (!block) return true;

        var results = list.Select(c => new CardPileAddResult
        {
            success = false,
            cardAdded = c,
            oldPile = c.Pile,
            targetPile = newPile.Type,
            modifyingModels = null
        }).ToList();

        __result = Task.FromResult<IReadOnlyList<CardPileAddResult>>(results);
        CombatLog.CardBlocked(owner.NetId, list[0].Id.Entry, newPile.Type.ToString());
        return false;
    }
}
