using System.Reflection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib;
using TeamRevive.Diagnostics;

namespace TeamRevive.Downed;

/// <summary>
/// 濒死状态的状态机与游戏侧流程：挂守卫、进入倒地、扣条、衰减、复活、真死。
/// 这里只负责“做什么”；具体数值见 <see cref="DownedRules"/>，伤害/回合钩子见 <see cref="DownedPower"/>。
/// </summary>
public static class DownedService
{
    /// <summary>当前战斗状态；供 TestPilot 读取，不参与玩法。</summary>
    internal static ICombatState? CurrentCombat { get; private set; }

    public static void Initialize()
    {
        RitsuLibFramework.SubscribeLifecycle<CreatureAddedToCombatEvent>(OnCreatureAdded);
        RitsuLibFramework.SubscribeLifecycle<CombatStartingEvent>(OnCombatStarting);
        RitsuLibFramework.SubscribeLifecycle<CombatEndedEvent>(OnCombatEnded);
    }

    private static void OnCreatureAdded(CreatureAddedToCombatEvent evt)
    {
        if (!TeamReviveSettings.Enabled) return;
        if (evt.Creature == null || !evt.Creature.IsPlayer) return;
        TaskHelper.RunSafely(EnsureGuardAsync(evt.Creature));
    }

    private static void OnCombatStarting(CombatStartingEvent evt)
    {
        if (!TeamReviveSettings.Enabled || evt.CombatState == null) return;

        CurrentCombat = evt.CombatState;
        CombatLog.CombatStart(evt.CombatState.Players.Count, string.Join(",", evt.CombatState.Players.Select(p => p.NetId)));
        Testing.TestPilotLink.TryRegister();
        IconResolver.Resolve();

        // JmcModLib 可能晚于本 Mod 加载；Entry.Initialize 已经尝试过一次，这里在进战斗时再补一次。
        Entry.TryRegisterJmcModLib(Assembly.GetExecutingAssembly());

        foreach (var player in evt.CombatState.Players)
        {
            TaskHelper.RunSafely(EnsureGuardAsync(player.Creature));
        }
    }

    private static void OnCombatEnded(CombatEndedEvent evt)
    {
        CombatLog.CombatEnd();
        CurrentCombat = null;
    }

    /// <summary>每个玩家在战斗开始时挂一个隐藏的守卫 Power；重复调用是安全的。</summary>
    public static async Task EnsureGuardAsync(Creature creature)
    {
        if (creature == null || !creature.IsPlayer || !creature.IsAlive) return;
        if (creature.HasPower<DownedPower>()) return;
        await PowerCmd.Apply<DownedPower>(new ThrowingPlayerChoiceContext(), creature, 1m, null, null, silent: true);
    }

    /// <summary>场上是否还有“活着且未倒地”的队友可以救援。</summary>
    public static bool HasRescuableAlly(Creature owner)
    {
        var state = owner.CombatState;
        if (state == null) return false;

        foreach (var player in state.Players)
        {
            var ally = player.Creature;
            if (ally == null || ally == owner || !ally.IsAlive) continue;
            var power = ally.GetPower<DownedPower>();
            if (power == null || !power.IsDowned) return true;
        }

        return false;
    }

    /// <summary>进入濒死：锁 1 血、清格挡/灾厄/宠物、自动 ready，挂可见标记。</summary>
    public static async Task EnterDownedAsync(DownedPower power)
    {
        var owner = power.Owner;
        var player = owner.Player;
        if (player == null || power.IsDowned) return;

        power.BeginDowned();

        // 只保命：不动手牌、不动牌堆；手牌由原版回合结束流程正常清入弃牌堆。
        if (owner.CurrentHp != 1) owner.SetCurrentHpInternal(1m);
        if (owner.Block > 0) owner.LoseBlockInternal(owner.Block);

        if (owner.HasPower<DoomPower>())
        {
            await PowerCmd.Remove<DoomPower>(owner);
        }

        foreach (var pet in owner.Pets.ToList())
        {
            if (pet.IsAlive)
            {
                await CreatureCmd.Kill(pet, force: true);
            }
        }

        CombatLog.Downed(player.NetId, power.BarMax, power.DownsThisCombat);
        SkipTurn(player);
        PlayDownedPose(owner);
        await EnsureMarkerAsync(owner);

        UiRefresh.Refresh(owner);

        Entry.Logger.Info(
            $"[TeamRevive] player {player.NetId} downed: bar {power.BarCurrent}/{power.BarMax} (death #{power.DownsThisCombat})");
    }

    /// <summary>倒地姿势复用原版死亡动画；复活时由 <see cref="PlayRevivePose"/> 站起。</summary>
    private static void PlayDownedPose(Creature owner)
    {
        try
        {
            NCombatRoom.Instance?.GetCreatureNode(owner)?.SetAnimationTrigger("Dead");
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] downed pose failed: {ex.Message}");
        }
    }

    /// <summary>扣复活条；条打空时在同一个调用链里完成复活，避免异步分叉。</summary>
    public static async Task DrainAsync(DownedPower power, int amount, PlayerChoiceContext? choiceContext = null)
    {
        if (!power.IsDowned || amount <= 0) return;

        power.AddDrain(amount);
        CombatLog.Drain(power.Owner.Player?.NetId ?? 0, amount, power.BarCurrent, power.BarMax,
            power.Owner.CombatState?.Players.Count ?? 0, "");
        Entry.Logger.Info($"[TeamRevive] bar drain {amount} -> {power.BarCurrent}/{power.BarMax}");

        if (power.BarCurrent <= 0)
        {
            await ReviveAsync(power, choiceContext);
            return;
        }

        UiRefresh.Refresh(power.Owner);
    }

    /// <summary>我方回合开始时的复活条衰减；全 peer 都会走到这里。</summary>
    public static async Task DecayAsync(DownedPower power)
    {
        if (!power.IsDowned) return;

        // 没有可救援队友时转真死，交给原版判负，避免全员倒地卡死。
        if (!HasRescuableAlly(power.Owner))
        {
            await RealDeathAsync(power, "no rescuable ally");
            return;
        }

        int newCap = DownedRules.DecayCap(power.BarMax, TeamReviveSettings.DecayPercent);

        if (newCap < DownedRules.MinBarValue && !TeamReviveSettings.LowerBoundOne)
        {
            await RealDeathAsync(power, "bar decayed to 0");
            return;
        }

        power.ApplyDecay(Math.Max(DownedRules.MinBarValue, newCap));
        UiRefresh.Refresh(power.Owner);

        Entry.Logger.Info($"[TeamRevive] bar decay -> {power.BarCurrent}/{power.BarMax}");
    }

    private static async Task RealDeathAsync(DownedPower power, string reason)
    {
        var owner = power.Owner;
        var player = owner.Player;

        power.ClearDowned();
        CombatLog.RealDeath(player?.NetId ?? 0, reason);
        Entry.Logger.Info($"[TeamRevive] player {player?.NetId} real death ({reason})");

        await CreatureCmd.Kill(owner, force: true);
    }

    /// <summary>治疗到复活条上限，清灾厄/标记，并给复活者挂一个额外回合。</summary>
    public static async Task ReviveAsync(DownedPower power, PlayerChoiceContext? choiceContext = null)
    {
        var owner = power.Owner;
        var player = owner.Player;
        if (player == null) return;
        if (power.IsReviving || !power.IsDowned) return;   // 防止同一次伤害/治疗重复触发

        power.SetReviving(true);
        try
        {
            int healTo = Math.Max(DownedRules.MinBarValue, power.BarMax);
            power.ClearDowned();

            if (owner.HasPower<DoomPower>())
            {
                await PowerCmd.Remove<DoomPower>(owner);
            }

            if (owner.HasPower<PoisonPower>())
            {
                await PowerCmd.Remove<PoisonPower>(owner);
            }

            int delta = healTo - owner.CurrentHp;
            if (delta > 0)
            {
                await CreatureCmd.Heal(owner, delta, true);
            }

            power.NoteRevived();
            CombatLog.Revive(player.NetId, owner.CurrentHp, power.RevivesThisCombat);
            await ApplyReviveCountAsync(owner);

            // 保持 ready，由原版在玩家回合结束时开一个额外回合；不在这里手动发牌/加能量。
            await TryGrantExtraTurnAsync(player);

            await PowerCmd.Remove<DownedMarkerPower>(owner);
            PlayRevivePose(owner);
            UiRefresh.Refresh(owner);

            Entry.Logger.Info(
                $"[TeamRevive] player {player.NetId} revived at {owner.CurrentHp} HP (revive #{power.RevivesThisCombat})");
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] revive failed for {player.NetId}: {ex}");
        }
        finally
        {
            power.SetReviving(false);
        }
    }

    /// <summary>
    /// 复刻原版 ExtraTurnPower（琥珀香）的额外回合入口，但使用隐藏的 ReviveExtraTurnPower：只挂 Power，
    /// 由 CombatManager.SwitchFromPlayerToEnemySide 在玩家回合结束时识别，
    /// 下一个 StartTurn 会清空 ready、正常发 5 张并重置能量。
    /// </summary>
    private static async Task TryGrantExtraTurnAsync(Player player)
    {
        try
        {
            var owner = player.Creature;
            if (owner == null || !owner.IsAlive) return;
            if (!CombatManager.Instance.IsInProgress) return;
            if (owner.CombatState?.CurrentSide != CombatSide.Player) return;
            if (CombatManager.Instance.PlayersTakingExtraTurn.Contains(player)) return;
            var existingReviveTurn = owner.GetPower<ReviveExtraTurnPower>();
            if (existingReviveTurn != null && existingReviveTurn.Amount > 0) return;
            var existingVanillaTurn = owner.GetPower<ExtraTurnPower>();
            if (existingVanillaTurn != null && existingVanillaTurn.Amount > 0) return;   // 已有琥珀香等额外回合时不叠加

            await PowerCmd.Apply<ReviveExtraTurnPower>(
                new ThrowingPlayerChoiceContext(),
                owner, 1m, null, null, silent: true);

            CombatLog.ExtraTurn(player.NetId);
            Entry.Logger.Info($"[TeamRevive] player {player.NetId} granted extra turn after revive");
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] extra turn grant failed for {player.NetId}: {ex.Message}");
        }
    }

    /// <summary>倒地状态下补一个可见的 Buff 标记；原版隐藏 Power 不会补建图标容器。</summary>
    public static async Task EnsureMarkerAsync(Creature owner)
    {
        try
        {
            if (owner.HasPower<DownedMarkerPower>()) return;
            await PowerCmd.Apply<DownedMarkerPower>(
                new ThrowingPlayerChoiceContext(), owner, 1m, null, null, silent: false);
            Entry.Logger.Info($"[TeamRevive] downed marker applied to {owner.Player?.NetId}");
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] marker apply failed: {ex}");
        }
    }

    private static void PlayRevivePose(Creature owner)
    {
        try
        {
            NCombatRoom.Instance?.GetCreatureNode(owner)?.StartReviveAnim();
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] revive pose failed: {ex.Message}");
        }
    }

    private static async Task ApplyReviveCountAsync(Creature owner)
    {
        var existing = owner.GetPower<ReviveCountPower>();
        if (existing == null)
        {
            await PowerCmd.Apply<ReviveCountPower>(
                new ThrowingPlayerChoiceContext(), owner, 1m, null, null, silent: true);
            return;
        }

        await PowerCmd.ModifyAmount(
            new ThrowingPlayerChoiceContext(), existing, 1m, null, null, silent: true);
    }

    /// <summary>倒地者自动 ready：结束回合按钮隐藏，手牌在原版回合结束时进入弃牌堆。</summary>
    public static void SkipTurn(Player player)
    {
        try
        {
            var manager = CombatManager.Instance;
            if (!manager.IsInProgress) return;
            manager.SetReadyToEndTurn(player, false, null);
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] skip turn failed: {ex.Message}");
        }
    }

    public static bool IsDowned(Player? player)
        => player?.Creature?.GetPower<DownedPower>()?.IsDowned == true;
}
