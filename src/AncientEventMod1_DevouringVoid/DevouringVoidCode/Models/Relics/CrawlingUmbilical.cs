using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DevouringVoidMod.Models.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>
/// 诡异脐带 / Crawling Umbilical（阶段 2 · T11）。
/// 每场战斗开始时向抽牌堆随机加入 1 张「寄生脐带」（牌组里没有这张牌）；
/// 寄生脐带带来的永久力量以 StrengthStacks 记录在这件遗物上（类似壶铃 Girya），每战开始时重新施加。
/// </summary>
public sealed class CrawlingUmbilical : ModRelicTemplate
{
    private int _strengthStacks;

    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/crawling_umbilical.png",
        IconOutlinePath: "res://images/relics/crawling_umbilical_outline.png",
        BigIconPath: "res://images/relics/crawling_umbilical.png");

    public override bool ShowCounter => true;

    public override int DisplayAmount => StrengthStacks;

    /// <summary>寄生脐带累计提供的永久力量（本局游戏持久化）。</summary>
    [SavedProperty]
    public int StrengthStacks
    {
        get => _strengthStacks;
        set
        {
            AssertMutable();
            _strengthStacks = value;
            InvokeDisplayAmountChanged();
        }
    }

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        HoverTipFactory.FromCardWithCardHoverTips<ParasiticUmbilical>()
            .Concat(new[] { HoverTipFactory.FromPower<StrengthPower>() });

    /// <summary>寄生脐带触发时调用：把本局的永久力量计数 +1。</summary>
    public void AddStrengthStacks(int amount = 1)
    {
        StrengthStacks += amount;
    }

    public override async Task BeforeCombatStart()
    {
        Flash();

        await CardPileCmd.AddToCombatAndPreview<ParasiticUmbilical>(
            Owner.Creature,
            PileType.Draw,
            1,
            Owner,
            CardPilePosition.Random);

        if (StrengthStacks > 0)
        {
            await PowerCmd.Apply<StrengthPower>(
                new ThrowingPlayerChoiceContext(),
                Owner.Creature,
                StrengthStacks,
                Owner.Creature,
                null);
        }
    }
}
