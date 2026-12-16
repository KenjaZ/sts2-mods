using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>
/// 盲目之种 / Blind Seed（阶段 3 · T17/T18）。
/// 三个效果：
///  1. 玩家攻击无视格挡（Harmony 补丁把玩家攻击伤害的 ValueProp 加上 Unblockable，见 Integration/BlindSeedPatches）；
///  2. 玩家不会受到虚弱、脆弱、易伤影响：施加给自己（当前遗物主人）的 WeakPower / FrailPower /
///     VulnerablePower 在这里被归零，并触发 Flash()；
///  3. 本地玩家持有遗物时敌人头顶的意图显示为问号、悬停不显示意图说明（同样是补丁，见 Integration/BlindSeedPatches）。
/// </summary>
public sealed class BlindSeed : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/blind_seed.png",
        IconOutlinePath: "res://images/relics/blind_seed_outline.png",
        BigIconPath: "res://images/relics/blind_seed.png");

    /// <summary>
    /// 免疫虚弱、脆弱、易伤：对遗物主人（Owner.Creature）施加的对应负面状态数量归零。
    /// 返回 true 时引擎会把它收进 receivedModifiers，并调用下面的 AfterModifyingPowerAmountReceived。
    /// </summary>
    public override bool TryModifyPowerAmountReceived(
        PowerModel canonicalPower,
        Creature target,
        decimal amount,
        Creature? applier,
        out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (!IsImmuneAffliction(canonicalPower) || target != Owner.Creature || amount <= 0m)
        {
            return false;
        }

        modifiedAmount = 0m;
        return true;
    }

    /// <summary>虚弱 / 脆弱 / 易伤被归零时触发遗物反馈（头顶 Flash）。</summary>
    public override Task AfterModifyingPowerAmountReceived(PowerModel power)
    {
        if (IsImmuneAffliction(power))
        {
            Flash();
        }

        return Task.CompletedTask;
    }

    private static bool IsImmuneAffliction(PowerModel power)
    {
        return power is WeakPower or FrailPower or VulnerablePower;
    }
}
