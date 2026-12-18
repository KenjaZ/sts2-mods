using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DevouringVoidMod.Models.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Events;

/// <summary>
/// 癫狂教徒 / Mad Cultist（Act1「Overgrowth」事件）。
/// 可反复倾听：每次失去 6 点生命并随机移除一张可移除牌（显示删牌预览动画）；
/// 夺取印记：失去 9 点最大生命，将未知烙印加入牌组。
/// </summary>
public sealed class MadCultist : ModEventTemplate
{
    private const string PageInitial = "INITIAL";
    private const string PageListen = "LISTEN";
    private const string PageLeft = "LEFT";
    private const string PageSeized = "SEIZED";

    private const decimal ListenHpLoss = 6m;
    private const decimal SeizeMaxHpLoss = 9m;

    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: "res://images/bg_mad_cultist.png");

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        // 倾听与夺取印记是二选一；叙事文本在各自进入后的场景页显示。
        return new[]
        {
            CreateListenOption(PageInitial),
            CreateSeizeOption(),
        };
    }

    private List<CardModel> GetRemovableCards()
    {
        if (Owner == null)
        {
            return new List<CardModel>();
        }

        return Owner.Deck.Cards.Where(card => card.IsRemovable).ToList();
    }

    private IReadOnlyList<EventOption> BuildListenOptions()
    {
        var cards = GetRemovableCards();
        return new[]
        {
            CreateListenOption(PageListen, cards),
            CreateLeaveOption(PageListen),
        };
    }

    private EventOption CreateListenOption(string page, IReadOnlyCollection<CardModel>? cards = null)
    {
        cards ??= GetRemovableCards();
        var key = ModOptionKey(page, "LISTEN");
        if (cards.Count == 0)
        {
            return new EventOption(this, null, key);
        }

        return new EventOption(this, Listen, key).ThatDoesDamage(ListenHpLoss);
    }

    private EventOption CreateLeaveOption(string page)
    {
        return new EventOption(this, Leave, ModOptionKey(page, "LEAVE"));
    }

    private EventOption CreateSeizeOption()
    {
        return new EventOption(
            this,
            Seize,
            InitialOptionKey("SEIZE"),
            EventCardHoverTips.For<UnknownBrand>());
    }

    private async Task Listen()
    {
        if (Owner == null)
        {
            return;
        }

        await CreatureCmd.Damage(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            ListenHpLoss,
            ValueProp.Unblockable | ValueProp.Unpowered,
            null,
            null);

        var cards = GetRemovableCards();
        if (cards.Count > 0)
        {
            var card = base.Rng.NextItem(cards);
            if (card != null)
            {
                // 与原版删牌一致：显示被删卡牌预览和动画。
                await CardPileCmd.RemoveFromDeck(card);
            }
        }

        SetEventState(PageDescription(PageListen), BuildListenOptions());
    }

    private Task Leave()
    {
        SetEventFinished(PageDescription(PageLeft));
        return Task.CompletedTask;
    }

    private async Task Seize()
    {
        if (Owner == null)
        {
            return;
        }

        await CreatureCmd.LoseMaxHp(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            SeizeMaxHpLoss,
            null);

        var brand = Owner.RunState.CreateCard<UnknownBrand>(Owner);
        await CardPileCmd.Add(brand, PileType.Deck);
        // 夺印后只显示叙事场景；没有额外选项，由事件结束后的“继续”回地图。
        SetEventFinished(PageDescription(PageSeized));
    }
}
