using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace TeamRevive.Downed;

/// <summary>本场战斗被救起过就会挂上，角标是本场复活次数。</summary>
[RegisterPower]
public sealed class ReviveCountPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override bool IsVisibleInternal => Amount > 0;

    public override LocString Title => new("team_revive_ui", "POWER_REVIVED.title");

    public override LocString Description => new("team_revive_ui", "POWER_REVIVED.description");

    public override PowerAssetProfile AssetProfile => IconResolver.DieForYou;
}
