using JmcModLib.Config;
using JmcModLib.Config.UI;

namespace TeamRevive.Downed;

/// <summary>
/// 配置交给 JmcModLib：它扫描这些静态成员、负责持久化并渲染设置页。
/// 游戏代码只读这里，不自己解析文件。
/// </summary>
public static class TeamReviveSettings
{
    private const string Group = "Team Revive";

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
}
