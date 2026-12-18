using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace TeamRevive.Downed;

/// <summary>
/// 只负责“濒死”图标的可见 Power（Buff 类型：玩家 Debuff 图标不渲染在血条下方）。守卫用的 DownedPower 在战斗开始时隐藏挂上，
/// 原版图标容器只在 Power 应用时创建图标，之后 IsVisible 变 true 不会补建，
/// 所以在倒地瞬间额外挂一个可见标记 Power。
/// </summary>
[RegisterPower]
public sealed class DownedMarkerPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override bool IsVisibleInternal => true;

    public override LocString Title => new("team_revive_ui", "POWER_DOWNED.title");

    public override LocString Description => new("team_revive_ui", "POWER_DOWNED.description");

    /// <summary>角标显示救援效率：100 / 50 / 33 …</summary>
    public override int DisplayAmount =>
        DownedRules.MultiplierPercent(Owner.CombatState?.Players.Count ?? 1, TeamReviveSettings.EffectiveMultiplayerScaling);

    public override PowerAssetProfile AssetProfile => IconResolver.DieForYou;
}
