using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Cards;

/// <summary>死光 / Death Ray（技能牌）。0 费 · 保留 · 消耗 · 先古卡模板；普通 2 张、升级 3 张。</summary>
public sealed class DeathRay : ModCardTemplate
{
    public override int MaxUpgradeLevel => 1;

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: "res://images/cards/death_ray.png");

    public override IEnumerable<CardKeyword> CanonicalKeywords => new[]
    {
        CardKeyword.Retain,
        CardKeyword.Exhaust,
    };

    protected override IEnumerable<DynamicVar> CanonicalVars => new[]
    {
        new CardsVar("Cards", 2),
    };

    public DeathRay()
        : base(0, CardType.Skill, CardRarity.Ancient, TargetType.None)
    {
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars.Cards.UpgradeValueBy(1m);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 失去 5 点生命值。
        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            5m,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            this,
            cardPlay);

        // 将 {Cards} 张升级过的随机稀有攻击牌（本角色卡池）加入手牌：普通 2 张，升级版 3 张。
        var candidates = from c in Owner.Character.CardPool.GetUnlockedCards(
                Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            where c.Type == CardType.Attack && c.Rarity == CardRarity.Rare
            select c;

        var cards = CardFactory
            .GetDistinctForCombat(Owner, candidates, base.DynamicVars.Cards.IntValue, Owner.RunState.Rng.CombatCardGeneration)
            .ToList();

        foreach (var card in cards)
        {
            CardCmd.Upgrade(card);
            CardCmd.ApplyKeyword(card, CardKeyword.Ethereal, CardKeyword.Exhaust);
            card.SetToFreeThisTurn();
        }

        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner);
    }
}
