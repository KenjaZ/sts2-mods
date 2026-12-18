using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Cards;

/// <summary>
/// 幻象 / Illusion：诅咒，永恒、不可打出。
/// 只在被抽到时随机化当时手牌中已有的可随机费用牌；之后抽到的牌不受影响。
/// </summary>
public sealed class Illusion : ModCardTemplate
{
    private static readonly FieldInfo LocalModifiersField = typeof(CardEnergyCost)
        .GetField("_localModifiers", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CardEnergyCost._localModifiers was not found.");

    private readonly List<(CardModel Card, LocalCostModifier Modifier)> _costModifiers = new();

    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedInCombat => false;

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: "res://images/cards/illusion.png");

    public override IEnumerable<CardKeyword> CanonicalKeywords => new[]
    {
        CardKeyword.Eternal,
        CardKeyword.Unplayable,
    };

    public Illusion()
        : base(-1, CardType.Curse, CardRarity.Curse, TargetType.None)
    {
    }

    public override Task AfterCardDrawn(
        PlayerChoiceContext choiceContext,
        CardModel card,
        bool fromHandDraw)
    {
        if (card != this || Owner == null || Pile == null || Pile.Type != PileType.Hand)
        {
            return Task.CompletedTask;
        }

        foreach (var other in PileType.Hand.GetPile(Owner).Cards.ToList())
        {
            if (other == this
                || other.EnergyCost.CostsX
                || other.EnergyCost.Canonical < 0
                || other.Keywords.Contains(CardKeyword.Unplayable))
            {
                continue;
            }

            var cost = Owner.RunState.Rng.CombatEnergyCosts.NextInt(4);
            var modifiers = GetLocalModifiers(other);
            int before = modifiers.Count;
            other.EnergyCost.SetThisTurnOrUntilPlayed(cost);
            if (modifiers.Count > before)
            {
                _costModifiers.Add((other, modifiers[modifiers.Count - 1]));
            }

            NCard.FindOnTable(other)?.PlayRandomizeCostAnim();
        }

        return Task.CompletedTask;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card == this && oldPileType == PileType.Hand && Pile?.Type != PileType.Hand)
        {
            RestoreCosts();
        }

        return Task.CompletedTask;
    }

    private static List<LocalCostModifier> GetLocalModifiers(CardModel card)
    {
        return (List<LocalCostModifier>)LocalModifiersField.GetValue(card.EnergyCost)!;
    }

    private void RestoreCosts()
    {
        foreach (var (card, modifier) in _costModifiers)
        {
            var modifiers = GetLocalModifiers(card);
            if (modifiers.Remove(modifier))
            {
                card.InvokeEnergyCostChanged();
            }
        }

        _costModifiers.Clear();
    }
}
