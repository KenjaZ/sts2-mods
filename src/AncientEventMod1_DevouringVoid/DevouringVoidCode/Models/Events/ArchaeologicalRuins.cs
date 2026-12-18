using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DevouringVoidMod.Models.Cards;
using DevouringVoidMod.Models.Relics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Events;

/// <summary>
/// 考古遗迹 / Archaeological Ruins（Act2「Hive」事件）。
/// 阅读手稿：选 2 张攻击/技能/能力牌，永久 -1 费并获得虚无；
/// 伸入裂缝：获得诅咒雕像和一张幻象。
/// </summary>
public sealed class ArchaeologicalRuins : ModEventTemplate
{
    private const string PageInitial = "INITIAL";
    private const string PageRead = "READ";
    private const string PageReach = "REACH";

    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: "res://images/bg_archaeological_ruins.png");

    public override bool IsAllowed(IRunState runState)
    {
        return runState.Players.All(player =>
            player.Deck.Cards.Count(card =>
                card.Type is CardType.Attack or CardType.Skill or CardType.Power) >= 2);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        return new[]
        {
            new EventOption(this, Read, ModOptionKey(PageInitial, "READ")),
            new EventOption(
                this,
                Reach,
                ModOptionKey(PageInitial, "REACH"),
                EventCardHoverTips.For<Illusion>()),
        };
    }

    private async Task Read()
    {
        if (Owner == null)
        {
            return;
        }

        var prompt = L10NLookup($"{Id.Entry}.pages.{PageRead}.selectionPrompt");
        var selected = (await CardSelectCmd.FromDeckGeneric(
                Owner,
                new CardSelectorPrefs(prompt, 2),
                card => card.Type is CardType.Attack or CardType.Skill or CardType.Power))
            .ToList();

        foreach (var card in selected)
        {
            if (!card.EnergyCost.CostsX)
            {
                var currentBase = card.EnergyCost.GetWithModifiers(CostModifiers.None);
                if (currentBase > 0)
                {
                    card.EnergyCost.SetCustomBaseCost(System.Math.Max(0, currentBase - 1));
                }
            }

            card.AddKeyword(CardKeyword.Ethereal);
        }

        // 阅读场景只显示叙事；无额外选项，由“继续”回地图。
        SetEventFinished(PageDescription(PageRead));
    }

    private async Task Reach()
    {
        if (Owner == null)
        {
            return;
        }

        await RelicCmd.Obtain<CursedArtifact>(Owner);
        var illusion = Owner.RunState.CreateCard<Illusion>(Owner);
        await CardPileCmd.Add(illusion, PileType.Deck);
        SetEventFinished(PageDescription(PageReach));
    }
}
