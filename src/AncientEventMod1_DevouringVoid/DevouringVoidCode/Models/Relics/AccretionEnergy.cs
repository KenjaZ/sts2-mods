using System.Collections.Generic;
using System.Threading.Tasks;
using DevouringVoidMod.Models.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>极聚化能量 / Accretion Energy（阶段 1 · T10）。</summary>
public sealed class AccretionEnergy : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/accretion_energy.png",
        IconOutlinePath: "res://images/relics/accretion_energy_outline.png",
        BigIconPath: "res://images/relics/accretion_energy.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        HoverTipFactory.FromCardWithCardHoverTips<DeathRay>();

    /// <summary>
    /// 战斗开始、抽初始手牌之前：将 2 张「死光」加入手牌。
    /// 写法同原版「冷光」遗物 RadiantPearl（BeforeHandDraw + 首回合），
    /// 所以死光排在初始抽到的所有手牌左边。
    /// </summary>
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner
            || Owner.PlayerCombatState is null
            || Owner.PlayerCombatState.TurnNumber != 1)
        {
            return;
        }

        Flash();
        var cards = new List<CardModel>
        {
            combatState.CreateCard<DeathRay>(Owner),
            combatState.CreateCard<DeathRay>(Owner),
        };
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner);
    }
}
