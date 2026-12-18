using JmcModLib.Config;
using JmcModLib.Config.UI;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace TeamRevive.Downed;

/// <summary>
/// 配置交给 JmcModLib：它扫描这些静态成员、负责持久化并渲染设置页。
/// 游戏代码只读这里，不自己解析文件。
/// </summary>
public static class TeamReviveSettings
{
    private const string Group = "Team Revive";

    /// <summary>本次联机 run 的主机快照；它只存在内存里，不写回 JMC 配置。</summary>
    internal sealed record HostSnapshot(
        bool Enabled,
        bool LowerBoundOne,
        int DecayPercent,
        bool MultiplayerScaling,
        int RevivePenaltyPercent);

    private static HostSnapshot? _hostSnapshot;
    private static bool _hostSyncFailed;

    private static bool IsClient =>
        RunManager.Instance?.NetService?.Type == NetGameType.Client;

    [Config("Enable Team Revive",
        group: Group,
        Order = 0,
        LocTable = "team_revive_ui",
        DisplayNameKey = "SETTINGS_ENABLED",
        DescriptionKey = "SETTINGS_ENABLED_DESC",
        GroupKey = "SETTINGS_SECTION")]
    [UIToggle]
    public static bool Enabled { get; set; } = true;

    [Config("Revive bar lower bound",
        group: Group,
        Order = 1,
        LocTable = "team_revive_ui",
        DisplayNameKey = "SETTINGS_LOWER_BOUND",
        DescriptionKey = "SETTINGS_LOWER_BOUND_DESC",
        GroupKey = "SETTINGS_SECTION")]
    [UIToggle]
    public static bool LowerBoundOne { get; set; } = true;

    [Config("Per-turn decay percent",
        group: Group,
        Order = 2,
        LocTable = "team_revive_ui",
        DisplayNameKey = "SETTINGS_DECAY",
        DescriptionKey = "SETTINGS_DECAY_DESC",
        GroupKey = "SETTINGS_SECTION")]
    [UISlider(0, 100, 1)]
    public static int DecayPercent { get; set; } = 25;

    [Config("Multiplayer damage scaling",
        group: Group,
        Order = 3,
        LocTable = "team_revive_ui",
        DisplayNameKey = "SETTINGS_MULTIPLAYER_SCALING",
        DescriptionKey = "SETTINGS_MULTIPLAYER_SCALING_DESC",
        GroupKey = "SETTINGS_SECTION")]
    [UIToggle]
    public static bool MultiplayerScaling { get; set; } = true;

    [Config("Revive cap penalty percent",
        group: Group,
        Order = 4,
        LocTable = "team_revive_ui",
        DisplayNameKey = "SETTINGS_REVIVE_PENALTY",
        DescriptionKey = "SETTINGS_REVIVE_PENALTY_DESC",
        GroupKey = "SETTINGS_SECTION")]
    [UISlider(0, 100, 1)]
    public static int RevivePenaltyPercent { get; set; } = 50;

    internal static HostSnapshot CaptureLocalSnapshot() =>
        new(Enabled, LowerBoundOne, DecayPercent, MultiplayerScaling, RevivePenaltyPercent);

    internal static HostSnapshot BeginHostRunSync()
    {
        _hostSyncFailed = false;
        _hostSnapshot = CaptureLocalSnapshot();
        return _hostSnapshot;
    }

    internal static void MarkHostSyncFailed() => _hostSyncFailed = true;

    internal static void ResetHostSync()
    {
        _hostSnapshot = null;
        _hostSyncFailed = false;
    }

    internal static void ApplyHostSnapshot(HostSnapshot snapshot)
    {
        _hostSnapshot = snapshot;
    }

    // 玩法代码一律读 Effective；本地 JMC 属性只作为单机/主机开局时的来源。
    public static bool EffectiveEnabled =>
        _hostSnapshot is { } snapshot
            ? !_hostSyncFailed && snapshot.Enabled
            : !IsClient && Enabled;

    public static bool EffectiveLowerBoundOne =>
        _hostSnapshot is { } snapshot
            ? snapshot.LowerBoundOne
            : !IsClient && LowerBoundOne;

    public static int EffectiveDecayPercent =>
        _hostSnapshot is { } snapshot
            ? snapshot.DecayPercent
            : IsClient ? 25 : DecayPercent;

    public static bool EffectiveMultiplayerScaling =>
        _hostSnapshot is { } snapshot
            ? snapshot.MultiplayerScaling
            : !IsClient && MultiplayerScaling;

    public static int EffectiveRevivePenaltyPercent =>
        _hostSnapshot is { } snapshot
            ? snapshot.RevivePenaltyPercent
            : IsClient ? 50 : RevivePenaltyPercent;
}
