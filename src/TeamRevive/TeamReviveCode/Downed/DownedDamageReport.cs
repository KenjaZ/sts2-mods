using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace TeamRevive.Downed;

/// <summary>
/// 给“伤害已发生、但 HP 被锁成 0”的倒地目标补一个报告伤害。
/// BlightStrike / ReaperFormPower 等派生效果读 DamageResult.TotalDamage；
/// 报告值是已经按多人倍率缩放过的攻击伤害，因此派生灾厄=攻击数值。
/// 不改 DamageResult.UnblockedDamage，避免真的掉血或触发击杀流程。
/// </summary>
internal static class DownedDamageReport
{
    private static readonly ConditionalWeakTable<DamageResult, StrongBox<int>> Reported = new();

    public static void Mark(DamageResult result, int reportedDamage)
    {
        if (reportedDamage <= 0) return;
        Reported.Remove(result);
        Reported.Add(result, new StrongBox<int>(reportedDamage));
    }

    public static bool TryGet(DamageResult result, out int reportedDamage)
    {
        if (Reported.TryGetValue(result, out var box))
        {
            reportedDamage = box.Value;
            return true;
        }

        reportedDamage = 0;
        return false;
    }
}
