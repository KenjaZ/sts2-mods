using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Cards;

/// <summary>
/// 未知烙印 / Unknown Brand：任务牌，不可打出。进入 Act2 时变为升级版吞噬烙印+。
/// </summary>
public sealed class UnknownBrand : ModCardTemplate
{
    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedInCombat => false;

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: "res://images/cards/unknown_brand.png");

    public override IEnumerable<CardKeyword> CanonicalKeywords => new[]
    {
        CardKeyword.Unplayable,
    };

    public UnknownBrand()
        : base(-1, CardType.Quest, CardRarity.Quest, TargetType.None)
    {
    }

    public override async Task AfterActEntered()
    {
        if (Owner == null || Owner.RunState.CurrentActIndex != 1)
        {
            return;
        }

        if (Pile == null || Pile.Type != PileType.Deck)
        {
            return;
        }

        var replacement = Owner.RunState.CreateCard<DevouringBrand>(Owner);
        CardCmd.Upgrade(replacement);
        PlayerCmd.CompleteQuest(this);
        await CardCmd.Transform(this, replacement);
    }
}
