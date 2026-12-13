using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace TeamRevive.Downed;

/// <summary>
/// 复活者的额外回合。行为复刻原版 <see cref="MegaCrit.Sts2.Core.Models.Powers.ExtraTurnPower"/>，
/// 但不显示 buff 图标，避免复活后多出一个“额外回合”图标。
/// </summary>
[RegisterPower]
public sealed class ReviveExtraTurnPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override bool IsVisibleInternal => false;

    public override LocString Title => new("team_revive_ui", "POWER_EXTRA_TURN.title");

    public override LocString Description => new("team_revive_ui", "POWER_EXTRA_TURN.description");

    public override bool ShouldTakeExtraTurn(Player player)
        => Amount > 0 && player == Owner.Player;

    public override async Task AfterTakingExtraTurn(Player player)
    {
        if (player == Owner.Player)
        {
            await PowerCmd.Decrement(this);
        }
    }
}
