# Team Revive 实现规格（技术文档）

> 状态：**设计规格 + v0.1 已实现**。本文是“怎么做”的文档，玩法规则见 [../gameplay/current-design.md](../gameplay/current-design.md)。
> 依据：游戏反编译源码 `D:\DSH Workspace\Mods\tools\decompiled\sts2_full`、官方 API XML `游戏目录\data_sts2_windows_x86_64\sts2.xml`、RitsuLib 文档、以及工坊同类 Mod 的**行为**观察（未复制其代码）。
> 最后更新：2026-12-12

---

## 1. 一句话架构

**玩家不会真的死**：在死亡判定的钩子里拦下来，把“倒地”做成一个挂在玩家身上的战斗 Power —— 血条换成复活条、敌人伤害无效、队友伤害转成条损失、每回合自动跳过并衰减，条打空则治疗到“条上限”的血量复活。不真死 ⇒ 牌库/手牌/能量/遗物订阅都不用重建。

## 2. 方案选型

| 方案 | 做法 | 代价 | 结论 |
|---|---|---|---|
| **A. 死亡拦截（推荐）** | `Hook.ShouldDie` 拦住队友死亡，挂 `DownedPower` 进入倒地态 | 玩家 HP 停在 1，需要自己跳过回合、挡住敌人伤害 | ✅ 采用 |
| B. 真死复活 | 让玩家真死，事后再重建战斗状态 | 牌库被清、hook 失活、需要重做目标池、ready 状态、复活协议 | ❌ 风险过高 |

选 A 的关键依据（源码事实）：

1. `CreatureCmd.Kill` 里，死亡前会问 `Hook.ShouldDie(...)`；任一 model 返回 `false` 就进“阻止死亡”分支，然后触发 `Hook.AfterPreventingDeath`（`CreatureCmd.cs:735-810`）。这是官方给“复活药水 / 不死”类效果留的标准入口。
2. `Creature.HealInternal` 在“死 → 活”时触发 `Creature.Revived` 事件并 `Player.ActivateHooks()`（`Creature.cs:494-503`）。复活就是一次 `CreatureCmd.Heal`，走原版路径。
3. `Player.ReviveBeforeCombatEnd()` 本身就是战斗结束时把玩家治疗到 **1 HP** 的原版逻辑（`Player.cs:836-842`）——和策划说的“1 滴血复活，剩下交给游戏”一致。
4. 真死路径会 `CombatManager.HandlePlayerDeath → RemoveDeadPlayerCardsFromCombat` 把 **手牌/抽牌堆/弃牌堆/消耗堆/出牌堆全部移出战斗**（`CombatManager.cs:1307-1345`）。方案 A 根本不触发这里，**Q10 的“牌库被清空”问题不存在**。

## 3. 关键游戏侧事实（实现要依赖的）

| 事实 | 位置 |
|---|---|
| `Creature.IsAlive/IsDead`、`Died`/`Revived` 事件、`HpDisplay` 属性 | `Core.Entities.Creatures/Creature.cs:206-351` |
| 死亡判定链：`Hook.BeforeDeath` → `Hook.ShouldDie` → `Died` 事件 → `Hook.AfterDeath` | `Core.Commands/CreatureCmd.cs:735-810` |
| 阻止死亡后：`Hook.AfterPreventingDeath`，可在此把 HP 抬回 1 | `CreatureCmd.cs:798-810`；`Player.cs:872` |
| 每玩家 HP 损失链：`ModifyHpLostBeforeOsty` →（Osty 重定向）→ `ModifyHpLostAfterOsty`，**同时用于实际结算和卡面预览**（入参 `DamagePreviewTiming`） | `Core.Models/AbstractModel.cs:1773-1838`；`Hook.cs:1793-1825` |
| 回合开始发牌：`Hook.ModifyHandDraw(…, 5m, …)` 算出手牌数后 `CardPileCmd.Draw(ctx, handDraw, player, fromHandDraw: true)` | `CombatManager.cs:908-955` |
| 抽牌/弃牌命令：`CardPileCmd.Draw/Shuffle`、`CardCmd.Discard` | `CardPileCmd.cs:973/1077`；`CardCmd.cs:147-157` |
| 卡面伤害预览就是走这条链算的 | `Localization.DynamicVars/DamageVar.cs:30-54` |
| 目标合法性（卡）是普通实例方法，可直接 patch | `Core.Models/CardModel.cs:1953-1976` |
| 目标合法性（药水）同样是普通方法 | `Core.Models/PotionModel.cs:264` |
| `TargetType`：`AnyEnemy/AllEnemies/RandomEnemy/AnyAlly/...` | `Core.Entities.Cards/TargetType.cs` |
| 灾厄在有灾厄的阵营回合结束前 `DoomKill` → `CreatureCmd.Kill` | `Core.Models.Powers/DoomPower.cs:40-77` |
| 沙虫类特殊吞噬用 `Kill(force:true)` **绕过** `ShouldDie` | `Core.Models.Powers/SandpitPower.cs:112-123` |
| 紫色“无限”血条外观是原生枚举 | `Core.Entities.Creatures/HpDisplay.cs`（`InfiniteWithNumbers` = 紫底 + 数字） |
| 血条渲染：`NHealthBar.RefreshValues / RefreshForeground / RefreshText` | `Core.Nodes.Combat/NHealthBar.cs:381-646` |
| 回合推进：`SetReadyToEndTurn / TryUndoReadyToEndTurn / IsPlayerReadyToEndTurn / AllPlayersReadyToEndTurn` | `Core.Combat/CombatManager.cs:963-1111` |
| 玩家死亡会被强制结束回合 `PlayerCmd.EndTurn(canBackOut:false)` | `CreatureCmd.cs:696-706` |
| Osty“为你而死”图标来自 `DieForYouPower`，图标路径由 entry 推导 | `Core.Models/Powers/DieForYouPower.cs`；`PowerModel.cs:103-137` |
| 战斗结束会对每个玩家调 `ReviveBeforeCombatEnd()`（1 HP） | `CombatManager.cs:1400-1403` |

## 4. 模块划分

```text
src/TeamRevive/
├─ TeamReviveCode/
│  ├─ Entry.cs                      Mod 入口：注册程序集、Harmony、lifecycle
│  ├─ Downed/
│  │  ├─ DownedPower.cs             核心：死亡拦截 + 倒地态 + 复活条状态
│  │  ├─ DownedRules.cs             纯函数：衰减、倍率、惩罚、取整（可单测）
│  │  ├─ DownedService.cs           战斗开始挂守卫、倒地/扣条/衰减/复活/真死流程
│  │  ├─ ReviveCountPower.cs        本场复活次数 buff
│  │  ├─ TeamReviveSettings.cs      配置（静态字段 + JmcModLib 设置页）
│  │  └─ UiRefresh.cs               强制刷新血条 UI
│  ├─ Patches/
│  │  ├─ CardTargetPatch.cs         CardModel.IsValidTarget：允许单体牌指向倒地队友
│  │  └─ HealthBarPatch.cs          NHealthBar：紫条 + cur/cap 数字 + 隐藏毒/灾厄叠色
│  └─ Ui/
│     └─ （预留悬停提示）
├─ localization/{zhs,eng}/team_revive_ui.json   只有 mod 自有文案
├─ docs/
├─ TeamRevive.csproj
├─ TeamRevive.json
└─ project.godot
```

## 5. 数据模型

### 5.1 DownedPower（战斗内唯一状态载体）

```csharp
public sealed class DownedPower : ModPowerTemplate
{
    // 守卫态（战斗一开始就挂在每个玩家身上，隐藏）
    public override bool IsVisible => IsDowned;      // 只有倒地后才显示图标
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;

    public int BarCurrent { get; }   // 复活条 cur
    public int BarMax { get; }       // 复活条 cap
    public int DownsThisCombat { get; }  // 本场倒地次数（复活惩罚用）
    public int RevivesThisCombat { get; }
    public bool IsDowned { get; }
}
```

- `Amount` 不参与玩法，仅用于 `DisplayAmount` 显示**当前救援倍率**（如 50 表示 50%，2 人局显示 100）。
- 血条数值不放 `Amount`：`Amount` 的变化会被原版力量/层数 UI 逻辑干扰，且自定义字段同步不可靠；改用 §12 的同步策略。

### 5.2 状态机

```text
       战斗开始
          │ 挂守卫 DownedPower（藏在身上，IsDowned=false）
          ▼
      GUARD ──HP 将归零 & 有可救援队友──► DOWNED
          ▲                                  │
          │                                  ├─ 每回合开始：cap=cap*3/4、cur=min(cur,cap)
          │                                  ├─ 队友单体攻击/毒/灾厄：cur -= floor(值/(n-1))
          │                                  ├─ 开关“下限1”关闭 且 cap 衰减到 0 ──► REAL_DEATH
          │                                  └─ cur<=0 ──► REVIVED（治疗到 cap、补抽 5 张）
          │                                                  │
          └──────────────────────────────────────────────────┘
                                （保留守卫，可再次倒地；复活次数 +1）
      GUARD/DOWNED ──沙虫吞噬等 force kill──► REAL_DEATH（不复活，清理状态）
```

### 5.3 关键判定

- `ShouldDie(creature)`：`creature == Owner` 时返回 `false`（阻止死亡）；但若 **场上已无可救援的存活队友**（其他人全在倒地或已真死）则返回 `true`，让原版判负，避免全员倒地卡死。
- `AfterPreventingDeath`：进入 `DOWNED`。此时 HP 已被扣到 0，需 `SetCurrentHpInternal(1)`；初始化 `BarMax = BarCurrent = floor(MaxHp × 0.5^DownedCount)`，`DownedCount++`。
- **倒地时杀掉宠物（奥斯提等）**：原版真死会顺手杀宠物（`CreatureCmd.cs:784-787`），我们拦住了死亡就得补上；否则 `DieForYouPower` 会把队友的攻击重定向到奥斯提，救不到人。
- 已 `DOWNED` 时再次被 `Kill(force:true)`：原版死亡流程会移除 Power、接管 UI；当前没有额外的 `Died` 处理分支。
- **防死锁**：场上没有可救援队友时（例如两人先后倒下），倒地者在我方回合开始时转真死，交给原版判负。
- **复活计数**：每成功复活一次，`RevivesThisCombat++`，并给该玩家挂一个可见的“复活次数”Power（图标同“为你而死”，`DisplayAmount = 复活次数`）；本场战斗没被复活过的不显示；战斗结束清除。

## 6. 数值规则实现

```csharp
// DownedRules.cs —— 纯函数，避免散落在各处
static int DecayCap(int cap)      => cap * 3 / 4;                     // 整数除法；cap>0 时必然至少降 1
static int ClampCurrent(int cur, int cap) => Math.Min(cur, cap);
static int PenaltyMax(int maxHp, int downs) => Math.Max(1, (int)(maxHp * Math.Pow(0.5, downs)));
static int TeamScale(int value, int playerCount) => value / Math.Max(1, playerCount - 1);  // 不保底
```

- **衰减时机**：`BeforeSideTurnStart(..., CombatSide.Player, ...)` 里对每个 `IsDowned` 的 owner 结算一次。全 peer 都执行 → 天然一致。
- **“下限为 1”开关**（默认开）：
  - 开：`cap = Math.Max(1, DecayCap(cap))`，永远打不死人，只会越来越容易救。
  - 关：`cap = DecayCap(cap)`；当 `cap` 降到 **0** 时，该玩家转 `REAL_DEATH`（解除拦截、走原版死亡流程：牌库清空、判负规则、战斗结束时 1 HP 复活都不再适用）。
  - 因为 `cap>0 ⇒ cap*3/4 < cap` 恒成立，**“每次至少衰减 1”是自动满足的**，不需要额外分支。
- **倍率**：`playerCount` = 当前战斗内玩家数（含倒地者）。
- **惩罚**：`DownsThisCombat` 在 `REAL_DEATH`/战斗开始时归零。
- **取整**：整数除法（向下取整），与策划“按游戏原版来、少做额外处理”一致；倍率结果 0 就 0。

## 7. 伤害与状态伤害的接入点

### 7.1 队友攻击 → 扣条（核心机制）

> **先解释这两个钩子名**：`Osty`（奥斯提）是死灵法师的宠物，它有个“为你而死”能力，会把主人受到的攻击**重定向**到自己身上。于是原版把“玩家掉血”拆成两段可修改点：
> - `ModifyHpLostBeforeOsty` = 重定向**之前**（伤害还没转给宠物）；
> - `ModifyHpLostAfterOsty` = 重定向**之后**（最终真正扣在谁身上）。
>
> 这两个名字纯粹是历史原因，和奥斯提没有必然关系；任何“改玩家实际掉血量”的效果都可以挂在这里。我们选 `AfterOsty`，拿到的是“最终落地的掉血量”，且在卡面预览时也会被调用（`DamagePreviewTiming` 参数）。

在 `DownedPower` 里覆写（无需 Harmony）：

```csharp
public override decimal ModifyHpLostAfterOsty(
    Creature target, decimal amount, ValueProp props,
    Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
{
    if (!IsDowned || target != Owner) return amount;
    int n = CombatState.PlayerCount;
    int scaled = TeamScale((int)amount, n);

    if (timing != DamagePreviewTiming.None)   // 卡面预览：返回缩放后的数字
        return scaled;

    if (dealer != null && dealer.IsPlayer)    // 队友打过来：不扣血，转成条损失
    {
        QueueBarDrain(scaled);                // 在 AfterModifyingHpLostAfterOsty 里异步结算
        return 0m;
    }
    return 0m;                                // 其他来源（毒、灼烧、环境）：直接无效
}
```

- 走这个 hook 的好处：**力量/易伤/虚弱等修正已经算完**，`amount` 就是玩家看到的实际伤害；`DamageVar.UpdateCardPreview` 也走同一条链（`DamageVar.cs:44-51`），所以**卡面数字自动显示缩放后的值**，不必改卡。
- 敌人伤害只在 HP 损失处拦（`ModifyHpLostAfterOsty` 返回 0），不再用 `ModifyDamageMultiplicative` 归零；否则怪物意图会显示 0（2026-12-12 修复 #2）。

### 7.2 毒 / 灾厄 → 扣条

当前规则（2026-12-13 毒/灾厄改版）：

- **灾厄**：打上去立即扣条，不挂 `DoomPower`；直接灾厄牌不缩放。
- **毒**：允许挂到倒地者身上；由 `PoisonPower.AfterSideTurnStart` 在倒地者自己回合开始时 tick，`AfterDamageReceived` 的毒 tick 分支扣条，不扣 HP。
- **直接毒/灾厄**不乘 `TeamScale`；**攻击直伤**仍按 `TeamScale`。
- **攻击附带的灾厄**等于缩放后的攻击数值：`DownedDamageReport` 报告 `TeamScale(IntendedHpLoss)`，`TryModifyPowerAmountReceived` 只按原值扣条。
- `TryModifyPowerAmountReceived` 对 `amount <= 0` 放行，确保 `PowerCmd.Decrement` 能正常减毒层，否则会每回合重复扣同一次毒。
- 复活时 `ReviveAsync` 同时移除 `PoisonPower` 和 `DoomPower`。

```text
PoisonPower.AfterSideTurnStart
  → Trigger
  → CreatureCmd.Damage(Unblockable|Unpowered, dealer/cardSource=null)
  → DownedPower.AfterDamageReceived 毒 tick 分支
  → DrainAsync（不缩放）
```

### 7.3 卡面数值（毒/灾厄）

- 直接毒/灾厄：卡面显示原值，3/4 人也不缩放；2/3/4 人实测 5/66 均保持。
- 攻击牌：伤害预览仍按 `TeamScale`。
- 攻击附带灾厄：派生值等于缩放后的攻击数值（3 人 Blight 4+4=8、4 人 3+3=6）。
- 原 A12 的“毒/灾厄 3/4 人卡面缩放”要求已作废。

### 7.4 治疗与 HP 锁

原版没有“治疗量修改”钩子（`AbstractModel` 里没有 `ModifyHeal*`），所以用“事后回锁”：

```csharp
public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
{
    if (IsDowned && creature == Owner && delta > 0)
        creature.SetCurrentHpInternal(1);   // 倒地期间治疗无效，HP 锁 1
}
```

- 规则：倒地期间 HP 永远为 1，任何来源的 HP 变化都不生效（治疗、上限变化、环境回复）。
- 好处：治疗药水丢过来也无副作用，不需要额外拦药水。

## 8. 回合与行动权

倒地者不能出牌、不能抽牌、不能卡住共享回合：

| 行为 | 实现 |
|---|---|
| 不能出牌 | `override bool ShouldPlay(CardModel card, …) => card.Owner != Owner.Player` |
| 不能抽牌 | `override bool ShouldDraw(Player p, …) => p != Owner.Player` |
| 每回合自动 ready | `override Task BeforeHandDraw(...)` 里 `CombatManager.Instance.SetReadyToEndTurn(player, canBackOut:false)` |
| 复活后恢复行动 | 复活时保持 ready，由 `ReviveAsync` 挂隐藏的 `ReviveExtraTurnPower`；原版在玩家回合结束切换到怪物回合前识别额外回合，下一次 `StartTurn` 清 ready、正常发 5 张、重置能量。不使用 `TryUndoReadyToEndTurn` |
| 能量 | 倒地期间不清零（我们没真死）；额外回合由原版 `StartTurn` 重置能量并正常发牌 |
| 复活后发牌 | 本回合结束由原版 `FlushPlayerHand` 把手牌清入弃牌堆；额外回合 `SetupPlayerTurn` 正常发 5 张，吃“抽牌数+X”/首抽遗物等加成 |

## 9. UI

| 元素 | 做法 |
|---|---|
| 紫色复活条 | Postfix `NHealthBar.RefreshValues`：有 `DownedPower && IsDowned` 时把 `_hpForeground.SelfModulate` 设为紫色（`C5BBED`，同原版无限血条前景），按 `cur/cap` 设宽度，`_hpLabel` 文本设为 `cur/cap` |
| 隐藏毒/灾厄叠色 | 同 patch 里把 `_poisonForeground/_doomForeground` 隐藏 |
| 濒死 buff 图标 | 借用 `DieForYouPower` 的美术：`PowerAssetProfile(IconPath: "res://powers/die_for_you.png", BigIconPath: 同)`；路径缺失时退回 `missing_power.png`（不崩） |
| 倍率显示 | `DownedPower.DisplayAmount` 返回 `100/(n-1)`，图标角标即为“救援效率 %” |
| 复活次数 buff | 复活后挂 `ReviveCountPower`（图标同样用 `die_for_you` 美术），`DisplayAmount = 本场复活次数`；没被复活过就不挂；战斗结束移除 |
| 可选中表现 | 第一版复用“友方可选中”高亮（`NCreature` 现有 targeting 高亮），不改美术 |
| 本地化 | 表名 `team_revive_ui`：`POWER_DOWNED.title/description`、`POWER_REVIVED.title/description`；**不要**新建 `settings_ui.json`/`rest_site_ui.json` |

## 10. 目标合法性

- `CardModel.IsValidTarget` 前缀补丁：
  - 原逻辑不变；
  - 新增：`TargetType == AnyEnemy`、`target` 是倒地队友、且 `RescueCardEligibility.IsEligible(card)` → true；
  - 白名单（按 DynamicVar 类型）：`DamageVar`、`CalculatedDamageVar`、`PowerVar<PoisonPower>`、`PowerVar<DoomPower>`、名称含 `Doom` 的 `CalculatedVar`；
  - 包含 `OstyDamageVar`（Osty 等玩家宠物）；`RescueSource` 识别玩家本人和 `dealer.PetOwner.Creature`；
  - 排除：`HpLossVar`（自身/手牌结算）、纯 debuff/功能牌（FEAR 等）；
  - 只放行“单体指定”类型，`AllEnemies/RandomEnemy/AllAllies` 天然不经过这里（它们没有目标选择），符合策划要求。
- 高亮：`TargetHighlightPatch` 共用同一白名单，通过 `NPlayerHand._currentCardPlay.Holder.CardModel` 取当前卡；取不到时回退旧的 AnyEnemy 高亮逻辑，实际出牌仍由 `CardTargetPatch` 拒绝。
- 药水：**v1 不改任何药水逻辑**。默认行为就是“严格区分”，成本为 0：
  - 伤害型药水基本都是 `TargetType.AnyEnemy`，`PotionModel.IsValidTarget` 要求目标在对面阵营，倒地队友是自己人 → 天然丢不上去；
  - 治疗/增益药水（`Self`/`AnyAlly`）能选中倒地队友，但 §7.4 的 HP 锁会让它无效，不会意外救人；
  - `污浊药水` 是 `TargetedNoCreature`（对商人），和倒地者无关。

  只有“**允许伤害药水丢给倒地队友并扣条**”才需要额外工作：药水分类（哪些算伤害）+ 把药水伤害接进 §7.1 的扣条路径 + 处理异类药水。估算半天到一天，收益低、回归面大，**建议不做**（真要做，留到 M4 之后单独立项）。
- 全体/随机伤害本来就不会选中倒地者（`IsHittable` 对 `IsDead` 为 false；倒地者虽活着，但敌方 AoE 只打玩家阵营全体——见 §13 风险 R4）。

## 11. 特殊击杀与战斗结束

- **沙虫（`SandpitPower`）**：`Kill(force:true)` 绕过 `ShouldDie` → 玩家真死。真死时 Power 随 `RemoveAllPowersAfterDeath` 清掉，UI 由原版死亡动画接管，**不需要专门分支**。
- 真死仍走原版：牌库清空、`HandlePlayerDeath`、战斗结束时 `ReviveBeforeCombatEnd`。
- **战斗结束**：Power 由原版 `AfterCombatEnd` 统一清理；复活计数与倒地次数随实例销毁归零。
- 全员倒地：`ShouldDie` 放行（无可救援队友）→ 原版判负；已经在倒地态但失去所有救援者时，下一个我方回合转真死（§5.3）。

## 12. 联机一致性

- 所有状态变更都发生在**全 peer 都会执行**的位置（Power 钩子、SideTurnStart、CardPlay 回放），先靠“确定性”同步。
- `DownedPower` 是普通 Power：`PowerCmd.Apply/Remove` 本身带网络同步；自定义字段（cur/cap/IsDowned/DownedCount）不随 Power 同步。
- **v1 未实现独立 resync 消息**，风险与兜底方案：
  1. 进入倒地 / 复活时各 peer 都会走到同一段代码；
  2. 若出现漂移，后续加 `Net/DownedNet.cs` 广播全量 `{netId, cur, cap, downedCount, isDowned, seq}`；
  3. 重连时在 `RunLoadedEvent` / `RoomEnteredEvent` 后请求一次全量校准。
- 主机权威：卡牌目标合法性由主机校验后再广播；客机只应用，不做本地判定写入。

## 13. 风险与待验证（按优先级）

| # | 风险 | 验证方式 | 退路 |
|---|---|---|---|
| R1 | `DamageVar` 预览是否真的经过 `ModifyHpLostAfterOsty` | 断点/日志打印 preview 调用；3 人局对比卡面与扣条 | 卡面预览改由专门补丁统一缩放 |
| R2 | `CreatureAddedToCombatEvent` 是否对玩家触发（守卫挂不上 ⇒ 机制整体失效） | 进战斗看 Power 是否挂上 / 看日志 | 改在 `CombatStartingEvent` 批量挂，或 patch `Hook.ShouldDie` |
| R3 | `BeforeHandDraw` 里 `SetReadyToEndTurn` 的时序是否安全（可能重复 ready / 死锁） | 双开跑 3 回合 | 改 `SideTurnStartingEvent` + `PlayerEndedTurn` 补偿 |
| R4 | 敌人 AoE 命中倒地者（`ModifyDamageMultiplicative=0` 会产出 0 伤害飘字） | 打一场有 AoE 的怪 | 让 `ShouldAllowHitting` 对“非玩家 dealer”拒绝（需看能否拿到 dealer） |
| R5 | `NHealthBar` 私有字段名随版本变 | 直接跑 | `AccessTools` 容错 + 找不到就跳过（不崩） |
| R6 | 与原版“复活药水/不死效果”冲突（同层 `ShouldDie`） | 带 `FairyInABottle` 测试 | 2026-12-13 E1/E2/E5 已测：首次倒地由 DownedPower 先拦截，不消耗妖精瓶/蜥蜴尾巴；真死路径另测 |
| R7 | 多人下状态漂移 | 双开/三开复测 | resync 消息 |
| R8 | 倒地者被 `PlayerCmd.EndTurn` 强制结束回合导致回合卡住 | 双开实测 | 主动 ready + 复活后撤销 ready |
| R9 | 倒地者宠物没死 → “为你而死”把队友攻击重定向到奥斯提，救不到人 | 带奥斯提打一次 | 倒地时 `CreatureCmd.Kill(pet, force:true)`（已实现） |
| R10 | 治疗把倒地者血量顶起来，UI 与状态不一致 | 用治疗药水测试 | §7.4 HP 锁（已实现） |
| R11 | 图标路径 `res://powers/die_for_you.png` 是否正确 | 进游戏看Power图标 | 换成 `atlases/power_atlas.sprites/die_for_you.tres` 或自备 PNG |

## 14. 配置项

| 项 | 默认 | 说明 |
|---|---|---|
| 启用本 Mod | 开 | 总开关；关闭时死亡拦截全部失效 |
| **复活条下限为 1** | **开** | 关掉后：条每回合仍至少衰减 1，衰减到 0 即**真死**，走原版死亡流程 |
| 每回合衰减比例 | 25 | 0–100，步进 1 |
| **多人伤害缩放** | **开** | 关闭后 3/4 人攻击/派生灾厄按原值；直接毒/灾厄本来就不缩放 |
| 复活上限惩罚百分比 | 50 | 0–100，步进 1；第 n 次倒地上限 = 最大生命 × ((100-p)/100)^n |

> 以上五项均由 `TeamReviveSettings` 注册到 JmcModLib；默认值即正式默认，设置页修改后静态字段即时生效。

## 15. 分阶段实施

| 阶段 | 内容 | 验收 |
|---|---|---|
| M0 | 工程骨架、`DownedPower` 空壳、注册、本地化 | 游戏启动日志无异常，Power 可注册 |
| M1 | 死亡拦截 → 倒地态 → 紫条 UI → 攻击扣条 → 打空复活（补抽 + 立即行动）→ 回合跳过 | 双开 2 人局跑通玩法文档 §12 验收清单 1–4、6–8 |
| M2 | 毒/灾厄改版 + 倍率 buff + 复活次数 buff | 直接毒/灾厄不缩放；攻击直伤缩放；毒原生 tick；复活清毒/灾厄 |
| M3 | 联机同步 / 重连 resync | 断线重连后条值一致 |
| M4 | 沙虫特殊击杀、战斗结束清理、下限开关（真死分支）、UI/文案打磨 | 沙虫战不复活；连续死亡 80/40/20 |

## 16. 工程约定

- Mod id `TeamRevive`，pck 名 `TeamRevive`，依赖 `STS2-RitsuLib 0.6.18`；工程骨架基于官方 RitsuLib Mod 模板。
- 构建必须带 `-p:RitsuLibAutoCopy=false`，否则 NuGet 包会尝试改写游戏目录里的 RitsuLib。
- 所有 Harmony 补丁集中在 `Patches/`；玩法修改先进 `docs/gameplay/current-design.md`，实现改动进本文。
- **不复制第三方 Mod 代码**：同类 Mod（`DixieDownedRescue`）只用于确认“哪些钩子可用”，具体实现独立编写。

## 17. 参考

- 反编译源码：`D:\DSH Workspace\Mods\tools\decompiled\sts2_full`（游戏 0.115.0）
- RitsuLib 文档：<https://miooowo.github.io/STS2-RitsuLib_Docs/en/>（patching / lifecycle / content authoring / localization）
- BaseLib：<https://github.com/Alchyr/BaseLib-StS2>（仅作 API 习惯参考）

## 18. 实现状态（2026-12-13）

v0.1.0 已编译（0 warning / 0 error）并部署到游戏 `Mods\TeamRevive\`；2/3/4 人 TestPilot 与 Steam 联机均已实测。

| 架构条目 | 状态 |
|---|---|
| §5 `DownedPower`（守卫/倒地/复活/计数） | 已实现 |
| §6 衰减与“下限 1”开关 | 已实现（开关走静态配置，默认开） |
| §7.1 队友伤害 → 扣条（含卡面预览缩放） | 已实现 |
| §7.2 毒/灾厄 | 已实现（灾厄即时；毒原生 tick；直接不缩放；攻击附带灾厄=攻击值） |
| §7.3 毒/灾厄卡面数字 | 已实现新语义（直接不缩放；攻击附带灾厄按攻击值） |
| §7.4 治疗回锁 | 已实现（`AfterCurrentHpChanged`） |
| §8 回合跳过 / 复活额外回合 | 已实现（隐藏 `ReviveExtraTurnPower`；2026-12-13 双人验证通过） |
| §9 紫色血条 / 濒死图标 / 复活次数 | 已实现（图标路径待验证，见 R11） |
| §10 卡牌目标合法性 | 已实现（动态变量白名单；FEAR 拒绝、Osty 已支持）；药水按方案 A 不动代码 |
| §11 沙虫 force kill | 未写专门分支，依赖 `Kill(force:true)` 绕过拦截 + 死亡清 Power；另加“无可救援队友 → 倒地者转真死”防死锁 |
| §12 联机 resync | **未实现**（当前靠各 peer 同一套钩子） |
| §14 设置页（JmcModLib） | 已实现（JmcModLib 配置；C2 验证） |

## 联机约束：改状态必须主机权威（2026-12-13 教训）

本轮尝试“倒地清手牌 + 拦截塞牌 + 复活挂额外回合”，在 2 人联机中失败：

- 客机视角显示 `0/80` HP、无复活条；主机也误判客机死亡 → 复活 `hp=0`；
- 曾出现抽牌堆/弃牌堆被掏空。

**原因**：这些改动在两端各自执行本地状态修改（`CardPile.AddInternal`、`NPlayerHand.Remove`、`PowerCmd.Apply`），客户端与主机的牌堆/HP 状态不同步。

**规则**：
1. 濒死状态（`IsDowned`、`HP=1`、条值、次数）以主机为准，客机只渲染；
2. 不要在两端的同一个 Hook 里各自改牌堆/手牌；
3. `NPlayerHand.Instance` 只代表本地玩家，远端玩家的手牌 UI 需另找节点；
4. 方案 3 相关思路保留，但要等主机权威同步做完再重做。

---

## 19. 2026-12-13 补充：濒死禁塞牌 + 复活额外回合

### 19.1 濒死禁塞牌

- 不在 `DownedPower` 里清手牌/牌堆，也不使用 `CardCmd.Exhaust` 清理（上一版 Exhaust 方案会误烧玩家自己的牌）。
- 新增 `Patches/CardInsertBlockPatch`，prefix `CardPileCmd.Add(IEnumerable<CardModel>, CardPile, ...)`：
  - 目标牌堆属于 `IsDowned` 玩家，且满足任一条件时拦截：
    - 目标是手牌（`PileType.Hand`）；
    - 卡是全新生成的（`CardModel.Pile == null`）；
    - `isChangingOwners == true`（队友/怪物把牌转给该玩家）。
  - 拦截方式：返回每个卡 `success=false` 的 `CardPileAddResult`，不调用原方法；`CardCmd.PreviewCardPileAdd` 会跳过失败结果，因此不会显示“塞进来的牌”。
  - 不拦同一玩家牌堆间的移动：原版回合结束 `FlushPlayerHand` 把濒死者手牌送入弃牌堆、已有牌的 Exhaust 都会正常执行。
- 依赖两端 `IsDowned` 一致；主机权威同步完成前，联机漂移仍可能出现“一端拦、一端不拦”。
- **2026-12-13 实测**：MechaKnight Flamethrower 的 4 张 BURN 全部 `card_blocked`，1002 手牌/抽牌/弃牌堆无 BURN，1001 正常拿到 4 张 BURN；1002 原有 11 张牌为抽 5/弃 5/消耗 1，无丢失。证据见 `src/TestPilot/out/TeamRevive/2026-12-13-revive-flow/`。

### 19.2 复活额外回合

- `ReviveAsync` 在治疗/清 doom/计数后调用 `TryGrantExtraTurnAsync`：
  - 当前是玩家回合、玩家存活、未在 `PlayersTakingExtraTurn`、且没有 `ReviveExtraTurnPower` / 生效中的原版 `ExtraTurnPower` 时，`PowerCmd.Apply<ReviveExtraTurnPower>(owner, 1)`。
  - 不手动发牌、不手动加能量，也不调用 `TryUndoReadyToEndTurn`。
- 原版 `CombatManager.SwitchFromPlayerToEnemySide` 在玩家回合结束时通过 `ShouldTakeExtraTurn` 识别该 Power；`StartTurn` 对额外回合玩家清空 `PlayersReadyToEndTurn` / `PlayersThatCannotUnEndTurn`，然后正常 `SetupPlayerTurn`（发 5 张、重置能量）。
- 时机：攻击牌扣条路径是 `await` 的；毒 tick 在 `AfterDamageReceived` 内 `await DrainAsync`；灾厄即时扣条仍走 `TaskHelper.RunSafely`。2026-12-13 已测毒 tick/复活/额外回合，未发现赶不上回合切换；F16 非毒无来源伤害仍待验证。
- 表现：`ReviveExtraTurnPower` 复刻原版 `ExtraTurnPower` 的 `ShouldTakeExtraTurn` / `AfterTakingExtraTurn`，但 `IsVisibleInternal=false`，所以复活后不会多出额外回合图标。
- **2026-12-13 实测**：两次复活均进入额外回合；1002 手牌 5、能量 3、按钮出现、额外回合内打出打击（敌人 704→698）；`godot.log` 记录 `is taking an extra turn due to ...REVIVE_EXTRA_TURN_POWER`，无 `StateDivergence`。

### 19.3 相关测试

见 `test-plan.md` N1/N5/N6/N7/N8；日志关键字 `card_blocked`、`extra_turn`。

2026-12-13 第一轮：N5（MechaKnight→手牌）、N6、N7、A11 通过；N8/N1 留到第二轮。
2026-12-13 第二轮：N8（琥珀香不叠加）✅；F1-F4（毒/灾厄扣条、倒地清灾厄、中毒不掉血）✅；2 人卡面=扣减（5/5、66/66）；N1 当时 ❌。
2026-12-13 白名单轮（当时）：N1 ✅（FEAR 被拒绝）；`BODY_SLAM` -10、`NO_ESCAPE` -10、`BYRD_SWOOP` -14、`POISONED_STAB` -9、`BLIGHT_STRIKE` -9（派生灾厄 0）、`REAPER_FORM` + 打击 -6（派生灾厄 0）；当时 `OstyDamageVar` 被排除，后续轮已支持。
2026-12-13 派生灾厄轮（当时）：`DownedDamageReport` 标记 `IntendedHpLoss`；后续改为按 `TeamScale` 报告，以保持攻击附带灾厄=攻击值。荒疫打击 80→62（-18）、死神形态+打击 62→50（-12）；中间版救援数字为 9/6，后续改为总扣条 18/12。
2026-12-13 总扣条数字轮：`DownedPower` 把一次救援动作中的直伤、毒、灾厄扣条累计，延迟 300ms 用 `NDamageNumVfx` 弹总数字；荒疫打击显示 18、死神形态+打击显示 12，和 bar 变化一致。
2026-12-13 左上角 HUD/Osty 轮：`UiRefresh` 通过 `NMultiplayerPlayerState.RefreshValues()` 刷新左上角 `_healthBar`（顺序必须是 UpdateHealthBarWidth → RefreshValues，否则 HealthBarPatch 的宽度会被覆盖）；`RescueSource` 接受玩家宠物 dealer，`OstyDamageVar` 加入白名单；`POKE` 60→54（-6），无 divergence。
2026-12-13 毒/灾厄改版：直接毒/灾厄不再 `TeamScale`；毒允许挂到倒地者，在 `PoisonPower.AfterSideTurnStart` tick 时经 `AfterDamageReceived` 扣条；`TryModifyPowerAmountReceived` 对负层数放行，避免毒层数卡住；复活 `ReviveAsync` 同时移除 `PoisonPower`/`DoomPower`；攻击附带灾厄由 `DownedDamageReport` 先缩放，`TryModify` 只按原值扣条。2/3/4 人、毒打空复活、触媒不额外触发均已实测。
联机测试方法注意：`console power <MODEL_ID>`（如 `STRENGTH_POWER`、`DOOM_POWER`）是网络同步的；TestPilot 的 `power` 命令只改本地状态，联机会造成 checksum divergence。完整记录见 `src/TestPilot/out/TeamRevive/2026-12-13-revive-flow/README.md` 与 `2026-12-13-n1-n8-f1-f4/README.md`。
