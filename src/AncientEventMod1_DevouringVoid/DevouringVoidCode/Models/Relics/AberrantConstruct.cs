using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>
/// 异形构造体 / Aberrant Construct（阶段 1 · T09；2026-12-15 选牌口径对齐原版 MummifiedHand）。
/// 打出一张实际消耗至少 3 点能量的牌后：手牌中随机一张牌本场战斗变为 0 费。
/// 2026-12-16：持续时间从「本回合」改为「本场战斗」。
/// 选牌优先"当前真的还要花能量"的牌（排除已经 0 费与 X 费），避免效果浪费；只看能量，不管星费。
/// </summary>
public sealed class AberrantConstruct : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/aberrant_construct.png",
        IconOutlinePath: "res://images/relics/aberrant_construct_outline.png",
        BigIconPath: "res://images/relics/aberrant_construct.png");

    /// <summary>打出一张实际消耗至少 3 点能量的牌后：手牌中随机一张牌本场战斗变为 0 费。</summary>
    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner || cardPlay.Resources.EnergySpent < 3)
        {
            return Task.CompletedTask;
        }

        var hand = PileType.Hand.GetPile(Owner).Cards;
        if (hand.Count == 0)
        {
            return Task.CompletedTask;
        }

        var rng = Owner.RunState.Rng.CombatCardSelection;

        // 照原版 MummifiedHand 的优先级（这里只看能量，不看星费）：
        // 1) 基础费用 > 0 的牌里，先挑当前实际还要花能量、且不是 X 费的；
        // 2) 没有就放宽到整手，挑当前实际还要花能量、非 X 费的；
        // 3) 再没有就退回基础费用 > 0 的牌（可能已被减到 0）；
        // 4) 最后整手兜底（和原版一样，保证随机数流仍消耗一次）。
        var baseCosting = hand
            .Where(c => c.EnergyCost.GetWithModifiers(CostModifiers.None) > 0)
            .ToList();

        var target = rng.NextItem(baseCosting.Where(StillCostsEnergy))
                     ?? rng.NextItem(hand.Where(StillCostsEnergy))
                     ?? rng.NextItem(baseCosting)
                     ?? rng.NextItem(hand);

        if (target == null)
        {
            return Task.CompletedTask;
        }

        target.EnergyCost.SetThisCombat(0);
        Flash();
        return Task.CompletedTask;
    }

    /// <summary>当前实际还要花能量，且不是 X 费（X 费不受 0 费效果影响）。</summary>
    private static bool StillCostsEnergy(CardModel card)
    {
        return !card.EnergyCost.CostsX && card.EnergyCost.GetWithModifiers(CostModifiers.All) > 0;
    }
}
