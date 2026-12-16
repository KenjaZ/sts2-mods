using System.Linq;
using System.Threading.Tasks;
using DevouringVoidMod.Models.Enchantments;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>噬灭之触 / Devouring Tentacle（阶段 1 · T08）。</summary>
public sealed class DevouringTentacle : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/devouring_tentacle.png",
        IconOutlinePath: "res://images/relics/devouring_tentacle_outline.png",
        BigIconPath: "res://images/relics/devouring_tentacle.png");

    public override bool HasUponPickupEffect => true;

    /// <summary>
    /// 拾取时：牌库中所有未被附魔的攻击牌与技能牌获得「噬灭」附魔
    /// （一次性，不影响后续抓到的牌；能力牌/状态牌/诅咒牌不附魔）。
    /// </summary>
    public override Task AfterObtained()
    {
        var devour = ModelDb.Enchantment<Devour>();
        foreach (var card in Owner.Deck.Cards.ToList())
        {
            if ((card.Type == CardType.Attack || card.Type == CardType.Skill) && devour.CanEnchant(card))
            {
                CardCmd.Enchant<Devour>(card, 1m);
            }
        }

        return Task.CompletedTask;
    }
}
