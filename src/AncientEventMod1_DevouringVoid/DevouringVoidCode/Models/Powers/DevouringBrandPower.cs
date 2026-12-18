using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Powers;

/// <summary>
/// 吞噬烙印的持续能力。只处理攻击牌造成的每段伤害：
/// BlockedDamage &gt; 0 时获得等量格挡；UnblockedDamage &gt; 0 时获得 1 层再生。
/// </summary>
public sealed class DevouringBrandPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        IconPath: "res://images/powers/devouring_brand_power.png",
        BigIconPath: "res://images/powers/devouring_brand_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (dealer != Owner
            || !target.IsEnemy
            || cardSource?.Type != CardType.Attack)
        {
            return;
        }

        if (result.BlockedDamage > 0)
        {
            await CreatureCmd.GainBlock(
                Owner,
                result.BlockedDamage,
                ValueProp.Unpowered,
                null);
        }

        if (result.UnblockedDamage > 0)
        {
            await PowerCmd.Apply<RegenPower>(
                choiceContext,
                Owner,
                1m,
                Owner,
                null);
        }
    }
}
