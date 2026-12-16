using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>
/// 癫狂回响 / Maddening Echo（阶段 2 · T13）。
/// 每回合第一次由卡牌效果抽牌时：额外抽 2 张，这 2 张本回合的费用各自独立随机为 0–3。
/// 遗物栏在“本回合还没触发”时保持 Active 脉冲（同原版 PaelsEye），触发时 Flash() 后转 Normal。
/// </summary>
public sealed class MaddeningEcho : ModRelicTemplate
{
    private bool _triggeredThisTurn;

    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/maddening_echo.png",
        IconOutlinePath: "res://images/relics/maddening_echo_outline.png",
        BigIconPath: "res://images/relics/maddening_echo.png");

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _triggeredThisTurn = false;
        Status = RelicStatus.Normal;
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == Owner.Creature.Side && participants.Contains(Owner.Creature))
        {
            _triggeredThisTurn = false;
            Status = RelicStatus.Active;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (_triggeredThisTurn || fromHandDraw || card.Owner != Owner)
        {
            return;
        }

        if (!IsCardEffectDraw(choiceContext))
        {
            return;
        }

        _triggeredThisTurn = true;
        Flash();
        Status = RelicStatus.Normal;

        var drawn = await CardPileCmd.Draw(choiceContext, 2, Owner);
        foreach (var extra in drawn)
        {
            // 每张独立随机 0–3，只持续本回合（同原版混淆费用用的 RNG 流）。
            extra.EnergyCost.SetThisTurn(Owner.RunState.Rng.CombatEnergyCosts.NextInt(4));
            NCard.FindOnTable(extra)?.PlayRandomizeCostAnim();
        }
    }

    /// <summary>
    /// 判断这次抽牌是不是“由卡牌效果引起”的。
    /// 注意：Hook.AfterCardDrawn 在调用本遗物前会把本遗物 push 到上下文栈顶，
    /// 所以不能用 LastInvolvedModel（那时是遗物自己）；要看它下面的那个模型。
    /// BranchingPlayerChoiceContext 不往自己的 ModelStack 里 push Source，要单独看 Source。
    /// </summary>
    private bool IsCardEffectDraw(PlayerChoiceContext choiceContext)
    {
        if (choiceContext is BranchingPlayerChoiceContext branching)
        {
            return branching.Source is CardModel;
        }

        var stack = choiceContext.ModelStack;
        if (stack == null)
        {
            return false;
        }

        using var enumerator = stack.GetEnumerator();
        if (!enumerator.MoveNext() || !ReferenceEquals(enumerator.Current, this))
        {
            return false;
        }

        // 栈顶是 Hook 刚 push 的 this；再往下那个才是真正发起抽牌的模型。
        return enumerator.MoveNext() && enumerator.Current is CardModel;
    }
}
