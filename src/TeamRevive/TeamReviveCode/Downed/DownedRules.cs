namespace TeamRevive.Downed;

/// <summary>
/// 纯数值规则，不碰游戏对象，方便单测与调参。
/// </summary>
public static class DownedRules
{
    public const int MinBarValue = 1;

    /// <summary>
    /// 本场战斗第 downs 次倒地的复活条上限。
    /// penaltyPercent=50 时等价于每次减半；0 不惩罚；100 从第二次起降到 1。
    /// </summary>
    public static int InitialBarMax(int maxHp, int downsThisCombat, int penaltyPercent)
    {
        int hp = Math.Max(MinBarValue, maxHp);
        int downs = Math.Clamp(downsThisCombat, 0, 20);
        int pct = Math.Clamp(penaltyPercent, 0, 100);
        double factor = Math.Pow((100 - pct) / 100.0, downs);
        return (int)Math.Max(MinBarValue, Math.Floor(hp * factor));
    }

    /// <summary>对倒地队友的数值缩放：1 / (队内人数 - 1)。2 人及以下或关闭缩放时不变。</summary>
    public static int TeamScale(int value, int playerCount, bool enabled)
    {
        if (!enabled || playerCount <= 2) return value;
        return value / (playerCount - 1);
    }

    /// <summary>界面上展示的救援效率百分比。</summary>
    public static int MultiplierPercent(int playerCount, bool enabled)
    {
        if (!enabled || playerCount <= 2) return 100;
        return 100 / (playerCount - 1);
    }

    /// <summary>每个我方回合开始时的新上限。cap&gt;0 时必然至少降 1。</summary>
    public static int DecayCap(int cap, int decayPercent)
    {
        int pct = Math.Clamp(decayPercent, 0, 100);
        return cap * (100 - pct) / 100;
    }
}
