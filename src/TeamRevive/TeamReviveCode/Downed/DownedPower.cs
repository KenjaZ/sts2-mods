using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace TeamRevive.Downed;

/// <summary>
/// 每个玩家战斗开始时都会带一个隐藏的守卫实例；倒地时同一个实例切换成可见的“濒死”状态，
/// 复活后回到隐藏态，可以再次倒地。
/// </summary>
[RegisterPower]
public sealed class DownedPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Single;

    // 守卫 Power 永远不显示图标：若显示会和 DownedMarkerPower 出现两个同名「濒死」buff。
    protected override bool IsVisibleInternal => false;

    public override LocString Title => new("team_revive_ui", "POWER_DOWNED.title");

    public override LocString Description => new("team_revive_ui", "POWER_DOWNED.description");

    /// <summary>图标借用奥斯提“为你而死”的原生素材，纯美术；路径从原版 power 实例解析。</summary>
    public override PowerAssetProfile AssetProfile => IconResolver.DieForYou;

    public bool IsDowned { get; private set; }

    public int BarCurrent { get; private set; }

    public int BarMax { get; private set; }

    public int DownsThisCombat { get; private set; }

    public int RevivesThisCombat { get; private set; }

    /// <summary>防止同一帧里 on-heal / drain 两条路径重复触发复活。</summary>
    public bool IsReviving { get; private set; }

    public void SetReviving(bool value) => IsReviving = value;

    private readonly List<CardPlay> _rescueCardPlays = new();
    private bool _revivePending;

    internal bool MarkRevivePending()
    {
        if (_rescueCardPlays.Count == 0) return false;
        _revivePending = true;
        return true;
    }

    /// <summary>角标显示当前救援效率（100 / 50 / 33 ...）。</summary>
    public override int DisplayAmount =>
        IsDowned ? DownedRules.MultiplierPercent(PlayerCount, TeamReviveSettings.EffectiveMultiplayerScaling) : 1;

    private int PlayerCount => Owner.CombatState?.Players.Count ?? 1;

    // ---------------------------------------------------------------- 状态切换

    public void BeginDowned()
    {
        int cap = DownedRules.InitialBarMax(Owner.MaxHp, DownsThisCombat, TeamReviveSettings.EffectiveRevivePenaltyPercent);
        DownsThisCombat++;
        BarMax = cap;
        BarCurrent = cap;
        IsDowned = true;
    }

    public void ApplyDecay(int newCap)
    {
        BarMax = Math.Max(1, newCap);
        BarCurrent = Math.Min(BarCurrent, BarMax);
    }

    public void AddDrain(int amount)
    {
        BarCurrent = Math.Max(0, BarCurrent - Math.Max(0, amount));
    }

    public void ClearDowned()
    {
        IsDowned = false;
        BarCurrent = 0;
    }

    public void NoteRevived()
    {
        RevivesThisCombat++;
    }

    // ---------------------------------------------------------------- 死亡拦截

    public override bool ShouldDie(Creature creature)
    {
        if (creature != Owner) return true;
        if (!TeamReviveSettings.EffectiveEnabled) return true;
        if (IsDowned) return true;
        return !DownedService.HasRescuableAlly(Owner);
    }

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Owner || IsDowned) return;
        await DownedService.EnterDownedAsync(this);
    }

    // ---------------------------------------------------------------- 伤害接入

    /// <summary>
    /// 队友的伤害不扣血，转成复活条扣减；卡面预览走同一条链，所以显示的就是实际扣减后的数字。
    /// 注意：真正扣条在 <see cref="AfterDamageReceived"/>，这里只负责“返回多少血损失”。
    /// 敌人伤害同样只拦在这里（返回 0），这样怪物意图仍显示正常数值，倒地者只是不吃伤害。
    /// </summary>
    public override decimal ModifyHpLostAfterOsty(
        Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (!IsDowned || target != Owner) return amount;

        int scaled = DownedRules.TeamScale((int)amount, PlayerCount, TeamReviveSettings.EffectiveMultiplayerScaling);
        if (timing != DamagePreviewTiming.None)
        {
            return scaled;
        }

        // 0 血损失：倒地者不该被打死，也不该掉血。
        return 0m;
    }

    /// <summary>
    /// 每次伤害实例只结算一次扣条。用 IntendedHpLoss（过格挡、过 ModifyHpLost 之前的意图伤害）
    /// 作为基数，避免预览路径重复计数。
    /// </summary>
    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props,
        Creature? dealer, CardModel? cardSource)
    {
        if (!IsDowned || target != Owner || !TeamReviveSettings.EffectiveEnabled) return;

        // 毒在 PoisonPower.Trigger 里是无来源、不可格挡、不受力量的伤害。
        // 它不经过 TryModifyPowerAmountReceived，必须在这里单独折算成条损失。
        if (IsPoisonTick(props, dealer, cardSource, result))
        {
            int poisonDamage = result.IntendedHpLoss;
            if (poisonDamage > 0)
            {
                await DownedService.DrainAsync(this, poisonDamage, choiceContext);
                AddRescueDamage(poisonDamage);
            }
            return;
        }

        if (!RescueSource.IsRescuingDealer(dealer, Owner)) return;   // 自己造成的伤害（如状态牌反噬）不算救援
        // 只有“卡牌造成的伤害”才算救援；遗物/能力/药水/环境的伤害不扣条（也不该指向倒地者）。
        if (cardSource == null) return;

        int scaled = DownedRules.TeamScale(result.IntendedHpLoss, PlayerCount, TeamReviveSettings.EffectiveMultiplayerScaling);
        if (scaled > 0)
        {
            await DownedService.DrainAsync(this, scaled, choiceContext);
            AddRescueDamage(scaled);
        }
    }

    private bool IsPoisonTick(ValueProp props, Creature? dealer, CardModel? cardSource, DamageResult result)
    {
        if (dealer != null || cardSource != null) return false;
        if (!props.HasFlag(ValueProp.Unblockable) || !props.HasFlag(ValueProp.Unpowered)) return false;
        if (Owner.GetPower<PoisonPower>() == null) return false;
        return result.IntendedHpLoss > 0;
    }

    // 把一次救援动作里的直伤、毒、灾厄扣条累计起来，延迟到动作结算完再弹一个总数字。
    private int _pendingRescueDamage;
    private int _pendingRescueGeneration;

    private void AddRescueDamage(int amount)
    {
        if (amount <= 0) return;

        _pendingRescueDamage += amount;
        int generation = ++_pendingRescueGeneration;
        TaskHelper.RunSafely(ShowRescueDamageAfterDelay(generation));
    }

    private async Task ShowRescueDamageAfterDelay(int generation)
    {
        await Task.Delay(300);
        if (generation != _pendingRescueGeneration) return;

        int total = _pendingRescueDamage;
        _pendingRescueDamage = 0;
        if (total > 0) ShowRescueDamageNumber(total);
    }

    /// <summary>
    /// 原版伤害数字走 UnblockedDamage；倒地目标实际 HP 损失是 0，所以原版不会弹数字。
    /// 这里按累计的救援扣条补一个总数字，直伤+毒/灾厄都会算进去。
    /// </summary>
    private void ShowRescueDamageNumber(int amount)
    {
        var vfx = MegaCrit.Sts2.Core.Nodes.Vfx.NDamageNumVfx.Create(Owner, amount, requireInteractable: false);
        if (vfx == null) return;

        var container = Owner.GetVfxContainer();
        if (container != null)
        {
            container.AddChildSafely(vfx);
        }
        else
        {
            MegaCrit.Sts2.Core.Nodes.NRun.Instance?.GlobalUi.AddChildSafely(vfx);
        }
    }

    /// <summary>倒地期间 HP 锁在 1：治疗、上限变化一律不生效。同时在这里补挂“濒死”图标标记。</summary>
    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (!IsDowned || creature != Owner) return;
        if (delta <= 0m) return;

        creature.SetCurrentHpInternal(1m);
        await DownedService.EnsureMarkerAsync(creature);
    }

    /// <summary>
    /// 灾厄仍然打上去立即折算成条；毒改为挂到倒地者身上，等原生 PoisonPower tick 再扣条。
    /// 直接毒/灾厄不再按多人倍率缩放；攻击附带灾厄由 DownedDamageReport 先缩放。
    /// </summary>
    public override bool TryModifyPowerAmountReceived(
        PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (!TeamReviveSettings.EffectiveEnabled || !IsDowned || target != Owner) return false;
        if (canonicalPower.Type != PowerType.Debuff) return false;

        bool fromTeammate = applier != null && applier.IsPlayer && applier != Owner;

        // 负数是原版自己在扣层数（例如 PoisonPower.Trigger 的 Decrement），
        // 必须放行，否则毒会永远停在原层数、每回合重复扣条。
        if (amount <= 0) return false;

        if (canonicalPower is PoisonPower)
        {
            if (fromTeammate)
            {
                modifiedAmount = amount;
                return false;   // 允许原生叠毒；tick 时再扣条
            }

            modifiedAmount = 0m;
            return true;
        }

        if (canonicalPower is DoomPower)
        {
            if (fromTeammate)
            {
                int drain = (int)amount;
                if (drain > 0)
                {
                    MegaCrit.Sts2.Core.Helpers.TaskHelper.RunSafely(DownedService.DrainAsync(this, drain));
                    AddRescueDamage(drain);
                }
            }

            modifiedAmount = 0m;
            return true;
        }

        modifiedAmount = 0m;
        return true;
    }

    // ---------------------------------------------------------------- 行动权

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        return !IsDowned || card.Owner != Owner.Player;
    }

    public override bool ShouldDraw(Player player, bool fromHandDraw)
    {
        return !IsDowned || player != Owner.Player;
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (IsDowned && player == Owner.Player)
        {
            DownedService.SkipTurn(player);
        }

        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (IsDowned && cardPlay.Target == Owner && cardPlay.Player != Owner.Player)
        {
            _rescueCardPlays.Add(cardPlay);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_rescueCardPlays.Contains(cardPlay))
        {
            if (!cardPlay.IsLastInSeries) return;
            _rescueCardPlays.Remove(cardPlay);
        }
        else if (!_revivePending)
        {
            return;
        }

        if (!_revivePending) return;

        _revivePending = false;
        await DownedService.ReviveAsync(this, choiceContext);
    }

    // ---------------------------------------------------------------- 回合衰减

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !IsDowned) return;
        await DownedService.DecayAsync(this);
    }
}
