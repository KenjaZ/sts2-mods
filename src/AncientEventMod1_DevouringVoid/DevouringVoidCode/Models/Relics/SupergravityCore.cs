using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace DevouringVoidMod.Models.Relics;

/// <summary>
/// 超引力核心 / Supergravity Core（阶段 3 · T16）。
/// 当你的攻击牌杀死一名敌人或击破一名敌人的格挡时，对随机敌人再打出一次该牌；可连锁，有"本场战斗最多额外打出次数"保险。
/// 设计要点（R1）：不在死亡/伤害钩子里直接打牌。触发只入队并 Flash；
/// 等当前牌结算完（AfterCardPlayedLate）再在循环里用 CardCmd.AutoPlay 出一张复制牌（dupe），
/// 这样嵌套的 AfterDeath / AfterCardPlayed 不会再递归进 AutoPlay。
/// 2026-12-16：追加「击破格挡」触发（用 AfterDamageGiven 拿 cardSource / WasBlockBroken）；
/// 同一张攻击牌对同一敌人的击破格挡与击杀只触发一次（避免多段攻击/同击双触发）。
/// </summary>
public sealed class SupergravityCore : ModRelicTemplate
{
    /// <summary>每场战斗最多额外打出这么多次（防"召唤敌人 + 群攻"无限连锁）。</summary>
    private const int MaxReplaysPerCombat = 20;

    private readonly Queue<CardModel> _pendingReplays = new();
    private readonly List<(CardModel Source, Creature Target)> _blockBreakTriggered = new();
    private int _replaysThisCombat;
    private bool _flushing;

    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://images/relics/supergravity_core.png",
        IconOutlinePath: "res://images/relics/supergravity_core_outline.png",
        BigIconPath: "res://images/relics/supergravity_core.png");

    public override Task BeforeCombatStart()
    {
        Reset();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        Reset();
        return Task.CompletedTask;
    }

    public override Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel? source,
        bool wasRemovalPrevented,
        float deathAnimLength)
    {
        if (wasRemovalPrevented || !creature.IsEnemy || source is null)
        {
            return Task.CompletedTask;
        }

        // 同一张攻击牌先击破该敌人的格挡、随后击杀（含多段攻击）时，只算一次触发。
        if (HasBlockBreakTriggered(source, creature))
        {
            return Task.CompletedTask;
        }

        TryEnqueueReplay(source);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 2026-12-16：「击破敌人格挡」触发。
    /// 用 AfterDamageGiven 而不是 AfterBlockBroken：前者带 cardSource，能确认是「你的攻击牌」并复制该牌；
    /// 后者只有 breaker 生物，拿不到攻击牌。只在 Block 被这次伤害打空时触发；击杀同击的重复由上面的记录去重。
    /// </summary>
    public override Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (!result.WasBlockBroken
            || !target.IsEnemy
            || cardSource is null
            || cardSource.Owner != Owner
            || cardSource.Type != CardType.Attack)
        {
            return Task.CompletedTask;
        }

        if (HasBlockBreakTriggered(cardSource, target))
        {
            return Task.CompletedTask;
        }

        _blockBreakTriggered.Add((cardSource, target));
        TryEnqueueReplay(cardSource);
        return Task.CompletedTask;
    }

    private bool HasBlockBreakTriggered(CardModel source, Creature target)
    {
        foreach (var pair in _blockBreakTriggered)
        {
            if (object.ReferenceEquals(pair.Source, source) && object.ReferenceEquals(pair.Target, target))
            {
                return true;
            }
        }

        return false;
    }

    private void TryEnqueueReplay(CardModel? source)
    {
        if (source is null || source.Owner != Owner || source.Type != CardType.Attack)
        {
            return;
        }

        var combatState = source.CombatState ?? Owner.Creature.CombatState;
        if (combatState is null || combatState.HittableEnemies.Count == 0)
        {
            return;
        }

        if (_replaysThisCombat + _pendingReplays.Count >= MaxReplaysPerCombat)
        {
            return;
        }

        // 只入队一张复制牌；真正的 AutoPlay 放到当前牌结算完之后（AfterCardPlayedLate）。
        // 复制在击杀当下创建：此时 source 在 Play 堆里，CreateClone 才合法；也保留当时的升级/附魔状态。
        _pendingReplays.Enqueue(source.CreateDupe(Owner));
        Flash();
    }

    public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 只处理遗物主人自己打出的牌；带"重放"的牌要等最后一次结算完再打（IsLastInSeries）。
        // 嵌套的 AfterCardPlayedLate 由外层的 while 循环统一处理。
        if (_flushing || cardPlay.Player != Owner || !cardPlay.IsLastInSeries || _pendingReplays.Count == 0)
        {
            return;
        }

        _flushing = true;
        try
        {
            while (_pendingReplays.Count > 0)
            {
                if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                {
                    _pendingReplays.Clear();
                    break;
                }

                if (_replaysThisCombat >= MaxReplaysPerCombat)
                {
                    _pendingReplays.Clear();
                    break;
                }

                var combatState = Owner.Creature.CombatState;
                if (combatState is null || combatState.HittableEnemies.Count == 0)
                {
                    _pendingReplays.Clear();
                    break;
                }

                var replay = _pendingReplays.Dequeue();
                _replaysThisCombat++;

                // 目标传 null：AnyEnemy 攻击由 AutoPlay 在存活敌人里随机选目标，AllEnemies / RandomEnemy 走原逻辑。
                await CardCmd.AutoPlay(choiceContext, replay, null);
            }
        }
        finally
        {
            _flushing = false;
        }
    }

    private void Reset()
    {
        _pendingReplays.Clear();
        _blockBreakTriggered.Clear();
        _replaysThisCombat = 0;
        _flushing = false;
    }
}
