namespace TeamRevive.Downed;

/// <summary>
/// 纯数值规则，不碰游戏对象，方便单测与调参。
/// </summary>
public static class DownedRules
{
    public const int MinBarValue = 1;

    /// <summary>本场战斗第 downs 次倒地的复活条上限 = 最大生命 / 2^downs。</summary>
    public static int InitialBarMax(int maxHp, int downsThisCombat)
    {
        int hp = Math.Max(MinBarValue, maxHp);
        long divider = 1L << Math.Clamp(downsThisCombat, 0, 20);
        return (int)Math.Max(MinBarValue, hp / divider);
    }

    /// <summary>对倒地队友的数值缩放：1 / (队内人数 - 1)。2 人及以下不变。</summary>
    public static int TeamScale(int value, int playerCount)
    {
        if (playerCount <= 2) return value;
        return value / (playerCount - 1);
    }

    /// <summary>界面上展示的救援效率百分比。</summary>
    public static int MultiplierPercent(int playerCount)
    {
        if (playerCount <= 2) return 100;
        return 100 / (playerCount - 1);
    }

    /// <summary>每个我方回合开始时的新上限。cap&gt;0 时必然至少降 1。</summary>
    public static int DecayCap(int cap, int decayPercent)
    {
        int pct = Math.Clamp(decayPercent, 0, 90);
        return cap * (100 - pct) / 100;
    }
}
