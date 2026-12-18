using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>
/// 诅咒雕像 / Cursed Statue（内部类 CursedArtifact）：本场战斗中进入消耗堆的牌获得虚无；
/// 玩家点击结束回合后，随机自动打出一张消耗堆中的虚无攻击/技能牌。
/// </summary>
public sealed class CursedArtifact : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/cursed_artifact.png",
        IconOutlinePath: "res://images/relics/cursed_artifact_outline.png",
        BigIconPath: "res://images/relics/cursed_artifact.png");

    public override Task AfterCardExhausted(
        PlayerChoiceContext choiceContext,
        CardModel card,
        bool causedByEthereal)
    {
        if (card.Owner == Owner)
        {
            card.AddKeyword(CardKeyword.Ethereal);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterAutoPostPlayPhaseEntered(
        PlayerChoiceContext choiceContext,
        Player player)
    {
        if (player != Owner)
        {
            return;
        }

        var candidates = PileType.Exhaust.GetPile(Owner).Cards
            .Where(card => card.Keywords.Contains(CardKeyword.Ethereal)
                && (card.Type == CardType.Attack || card.Type == CardType.Skill)
                && !card.Keywords.Contains(CardKeyword.Unplayable))
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        var chosen = Owner.RunState.Rng.CombatCardSelection.NextItem(candidates);
        if (chosen != null)
        {
            await CardCmd.AutoPlay(choiceContext, chosen, null);
        }
    }
}
