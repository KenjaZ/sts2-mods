using System.Collections.Generic;
using System.Threading.Tasks;
using DevouringVoidMod.Models.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Cards;

/// <summary>
/// 吞噬烙印 / Devouring Brand：能力牌。基础 1 费，升级后 0 费。
/// 攻击牌每段伤害：对格挡造成伤害 → 获得等量格挡；对生命造成伤害 → 获得 1 层再生。
/// </summary>
public sealed class DevouringBrand : ModCardTemplate
{
    public override int MaxUpgradeLevel => 1;

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: "res://images/cards/devouring_brand.png");

    public DevouringBrand()
        : base(1, CardType.Power, CardRarity.Event, TargetType.Self)
    {
    }

    protected override void OnUpgrade()
    {
        base.EnergyCost.UpgradeBy(-1);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DevouringBrandPower>(
            choiceContext,
            Owner.Creature,
            1m,
            Owner.Creature,
            this);
    }
}
