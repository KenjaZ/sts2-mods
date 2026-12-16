using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>
/// 疑团碎屑 / Mystery Debris（阶段 2 · T14/T15）。
/// 拾取时：地图上所有休息处变为问号（影响共享地图）。
/// 每场战斗结束的奖励阶段：随机二选一 —— 按原生休息逻辑回血，或随机升级牌库中一张牌。
/// </summary>
public sealed class MysteryDebris : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/mystery_debris.png",
        IconOutlinePath: "res://images/relics/mystery_debris_outline.png",
        BigIconPath: "res://images/relics/mystery_debris.png");

    public override bool HasUponPickupEffect => true;

    public override Task AfterObtained()
    {
        foreach (var point in Owner.RunState.Map.GetAllMapPoints().ToList())
        {
            if (point.PointType == MapPointType.RestSite)
            {
                point.PointType = MapPointType.Unknown;
            }
        }

        RunManager.Instance.InvokeMapChanged(clearDrawings: true);
        return Task.CompletedTask;
    }

    public override async Task BeforeCombatRewardOffered(RewardsSet rewards, CombatRoom room)
    {
        if (rewards.Player != Owner)
        {
            return;
        }

        // 随机数走 run 级 RNG（联机时各端一致）；用 Niche 这条“杂项”流，避免扰动地图/遭遇生成。
        var rng = Owner.RunState.Rng.Niche;

        // 随机二选一：休息 或 随机升级。
        if (rng.NextBool())
        {
            await Rest();
            return;
        }

        var upgradable = Owner.Deck.Cards.Where(card => card.IsUpgradable).ToList();
        if (upgradable.Count == 0)
        {
            // 牌库没有可升级的牌时退回休息，保证每场战斗后都有补偿。
            await Rest();
            return;
        }

        // 优先挑还没升级过的牌；没有的话才从“还能继续升级”的牌里挑（原版允许多次升级）。
        var unupgraded = upgradable.Where(card => card.CurrentUpgradeLevel == 0).ToList();
        var pool = unupgraded.Count > 0 ? unupgraded : upgradable;
        var target = pool[rng.NextInt(pool.Count)];

        Flash();
        CardCmd.Upgrade(target);
    }

    private async Task Rest()
    {
        Flash();
        await PlayerCmd.MimicRestSiteHeal(Owner, playSfx: false);
    }
}
