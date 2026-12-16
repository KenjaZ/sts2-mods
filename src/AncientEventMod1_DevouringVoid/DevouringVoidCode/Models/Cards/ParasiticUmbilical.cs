using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DevouringVoidMod.Models.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Cards;

/// <summary>
/// 寄生脐带 / Parasitic Umbilical（2026-12-15 改版；2026-12-15 晚去掉"复制"效果）。
/// 状态牌；不可打出；无虚无（不再虚无消耗）。
/// 回合结束时若仍在手中：失去 3 点生命值（每 +1 级多 3 点）→ 本局永久获得 1 点力量（计数挂在「诡异脐带」上）
/// → 然后这张牌升级。不再往抽牌堆加入复制。
/// 升级仿原版「凋萎」WITHER：`MaxUpgradeLevel = 0` + 自己的假升级等级，标题显示「寄生脐带+N」，
/// 假升级上限 +2，每级 `HpLoss` +3（最高 9）；每场战斗由遗物新生成的牌都是 0 级。
/// 卡面：0 级 `umbilical_parasite.png`，+1 用 `umbilical_parasite_1.png`，+2 用 `umbilical_parasite_2.png`。
/// </summary>
public sealed class ParasiticUmbilical : ModCardTemplate
{
    private const int MaxFakeUpgradeLevel = 2;
    private int _upgradeLevel;

    public override int MaxUpgradeLevel => 0;

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: "res://images/cards/umbilical_parasite.png");

    /// <summary>
    /// 按假升级等级换卡图：0 级原图，+1 用 `_1`，+2 用 `_2`。
    /// 走 RitsuLib 的 `CustomPortraitPath`（`CardPortraitPathPatch` 会优先用这个）。
    /// </summary>
    public override string? CustomPortraitPath => UpgradeLevel switch
    {
        <= 0 => "res://images/cards/umbilical_parasite.png",
        1 => "res://images/cards/umbilical_parasite_1.png",
        _ => "res://images/cards/umbilical_parasite_2.png",
    };

    public override IEnumerable<CardKeyword> CanonicalKeywords => new[]
    {
        CardKeyword.Unplayable,
    };

    public override bool HasTurnEndInHandEffect => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new HpLossVar(3m),
    };

    public override string Title
    {
        get
        {
            string title = base.Title;
            return UpgradeLevel > 0 ? $"{title}+{UpgradeLevel}" : title;
        }
    }

    /// <summary>假升级等级（同原版「凋萎」WITHER）。</summary>
    private int UpgradeLevel
    {
        get => _upgradeLevel;
        set
        {
            AssertMutable();
            _upgradeLevel = value;
        }
    }

    public ParasiticUmbilical()
        : base(-1, CardType.Status, CardRarity.Status, TargetType.None)
    {
    }

    /// <summary>
    /// 假升级：每级多扣 3 点生命值，标题显示 +N；最高 +2（同原版「凋萎」WITHER 的 FakeUpgrade 思路）。
    /// 因为 `MaxUpgradeLevel = 0`，普通升级不会走这里。
    /// </summary>
    public void FakeUpgrade()
    {
        if (UpgradeLevel >= MaxFakeUpgradeLevel)
        {
            return;
        }

        UpgradeLevel++;
        base.DynamicVars.HpLoss.UpgradeValueBy(3m);
    }

    protected override async Task OnTurnEndInHand(PlayerChoiceContext choiceContext)
    {
        // 失去 3 点生命值（+N 级时 3×(N+1)）；是"失去生命值"，不是最大生命值，也非法术伤害。
        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            base.DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            this,
            null);

        // 永久获得 1 点力量：本局累计值记录在「诡异脐带」上，战斗开始时由遗物重新施加。
        var umbilical = Owner.Relics.OfType<CrawlingUmbilical>().FirstOrDefault();
        umbilical?.AddStrengthStacks(1);
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        // 触发一次效果以后，这张牌升级（下一级多扣 3 点）。
        FakeUpgrade();
    }
}
