using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>旧日胞衣 / Elder Afterbirth（阶段 1 · T06）。</summary>
public sealed class ElderAfterbirth : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/elder_afterbirth.png",
        IconOutlinePath: "res://images/relics/elder_afterbirth_outline.png",
        BigIconPath: "res://images/relics/elder_afterbirth.png");

    public override bool HasUponPickupEffect => true;

    /// <summary>拾取时（2026-12-16 调整）：失去 15 点最大生命值。</summary>
    public override async Task AfterObtained()
    {
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, 15m, null);
    }

    /// <summary>每场战斗开始时：获得 1 层无实体和 4 层再生（2026-12-16 追加再生）。</summary>
    public override async Task BeforeCombatStart()
    {
        Flash();
        await PowerCmd.Apply<IntangiblePower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null);
        await PowerCmd.Apply<RegenPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 4m, Owner.Creature, null);
    }
}
