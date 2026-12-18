# Team Revive 实现规格（技术文档）

> 状态：**0.1.2 正式版，玩法已定稿**。本文描述当前实现，不再保留已放弃的方案选型。
> 玩法规则见 [../gameplay/current-design.md](../gameplay/current-design.md)。
> 最后更新：2026-12-17

## 1. 一句话架构

**玩家不会真的死**：在死亡判定钩子里拦下队友死亡，把“倒地”做成挂在玩家身上的战斗 Power。血条换成复活条；敌人伤害不扣 HP；队友的攻击/毒/灾厄转化为复活条损失；条打空后治疗到复活条上限并复活。因为不进入原版真死分支，牌库、手牌、能量、遗物订阅都不需要重建。

## 2. 关键游戏侧钩子

| 钩子/入口 | 用途 |
|---|---|
| `Hook.ShouldDie` / `Hook.AfterPreventingDeath` | 拦截玩家死亡并进入倒地态 |
| `ModifyHpLostAfterOsty` | 拦截 HP 损失，并给卡面预览返回缩放后的数值 |
| `AfterDamageReceived` | 统计实际攻击伤害、毒 tick、复活条扣减 |
| `BeforeCardPlayed` / `AfterCardPlayedLate` | 记录救援牌，整张牌结算后统一复活 |
| `TryModifyPowerAmountReceived` | 决定毒是否允许叠层、灾厄是否立即折算、负层数是否放行 |
| `Hook.AfterSideTurnStart`（`PoisonPower`） | 毒在倒地者自己回合开始时 tick |
| `CardModel.IsValidTarget` | 允许白名单单体牌指向倒地队友 |
| `CardPileCmd.Add` | 拦截倒地者获得新生成牌/跨玩家牌 |
| `NHealthBar.RefreshValues` | 绘制紫色复活条与 `cur/cap` |
| `Hook.AfterSideTurnStart`（`DownedPower`） | 玩家回合开始时衰减复活条 |
| `StartRunLobby.InitializeFromMessage` / `BeginRunForAllPlayers` | 清理/建立主机本局设置快照并广播 |

## 3. 模块划分

```text
src/TeamRevive/
├─ TeamReviveCode/
│  ├─ Entry.cs                       Mod 入口：注册、Harmony、JmcModLib 设置
│  ├─ Downed/
│  │  ├─ DownedPower.cs              死亡拦截、倒地态、复活条、伤害/毒/灾厄处理
│  │  ├─ DownedRules.cs              纯函数：倍率、衰减、复活惩罚、取整
│  │  ├─ DownedService.cs            战斗挂守卫、倒地、扣条、衰减、复活、真死
│  │  ├─ DownedDamageReport.cs       给派生灾厄报告缩放后的攻击伤害
│  │  ├─ DownedMarkerPower.cs        濒死可见标记 buff
│  │  ├─ ReviveCountPower.cs         本场复活次数 buff
│  │  ├─ ReviveExtraTurnPower.cs     复活额外回合隐藏 Power
│  │  ├─ TeamReviveSettings.cs       JmcModLib 可调参数
│  │  ├─ HostSettingsSync.cs         主机设置消息注册与广播
│  │  ├─ RescueSource.cs             判断伤害是否来自可救援队友/宠物
│  │  ├─ RescueCardEligibility.cs    单体牌白名单
│  │  ├─ IconResolver.cs             复用“为你而死”图标
│  │  └─ UiRefresh.cs                强制刷新血条 UI
│  ├─ Patches/
│  │  ├─ CardTargetPatch.cs          指向倒地队友的合法性
│  │  ├─ CardInsertBlockPatch.cs     倒地期间禁止进手牌
│  │  ├─ DownedDamageReportPatch.cs  攻击伤害报告修正
│  │  ├─ DownedPowerReactionGuardPatch.cs  倒地目标跳过受击 Power 反应
│  │  ├─ HostSettingsSyncPatches.cs  开局广播/加入清理设置快照
│  │  ├─ HealthBarPatch.cs           紫色复活条
│  │  └─ TargetHighlightPatch.cs     目标高亮
│  └─ localization/{zhs,eng}/team_revive_ui.json
├─ docs/
├─ TeamRevive.csproj
├─ TeamRevive.json
└─ project.godot
```

正式包不包含 TestPilot 接入、独立战斗日志或逐回合诊断日志。

## 4. 数据模型

### 4.1 `DownedPower`

每个玩家在战斗开始时都会挂一个隐藏的 `DownedPower` 守卫，只有 `IsDowned=true` 时才显示图标。

```csharp
public sealed class DownedPower : ModPowerTemplate
{
    public int BarCurrent { get; }       // 复活条当前值
    public int BarMax { get; }           // 复活条上限
    public int DownsThisCombat { get; }  // 本场倒地次数（复活惩罚用）
    public int RevivesThisCombat { get; }// 本场复活次数
    public bool IsDowned { get; }
    public bool IsReviving { get; }
    private bool _revivePending;           // 本张牌已打空复活条，等待牌结束
}
```

`Amount` 不参与玩法，只用于图标角标显示当前救援倍率（2 人 100、3 人 50、4 人 33；关闭缩放后显示 100）。

### 4.2 状态机

```text
战斗开始
  └─ 挂 GUARD（隐藏 DownedPower）
       │ HP 将归零，且场上有可救援队友
       ▼
    DOWNED（HP 锁 1，显示紫色复活条）
       ├─ 每个我方回合开始：按配置衰减 BarMax，BarCurrent=min(BarCurrent,BarMax)
       ├─ 队友攻击/毒/灾厄：扣 BarCurrent
       ├─ 多段攻击：整张牌结算期间保持 DOWNED，牌结束后只复活一次
       ├─ 没有可救援队友 / 下限关闭且衰减到 0 / force kill
       │      └─ REAL_DEATH（原版死亡流程）
       └─ BarCurrent 归 0
              └─ REVIVED（HP=BarMax，清毒/灾厄，本场复活次数+1，额外回合）
                   └─ 保留 GUARD，可再次进入 DOWNED
```

## 5. 伤害与复活条

### 5.1 敌方伤害

- `ModifyHpLostAfterOsty` 对倒地者返回 `0`，所以敌人攻击/环境伤害不扣 HP。
- 不用伤害归零补丁，怪物意图仍显示原始数值。
- 倒地者不是敌人的合法目标；敌人的 AoE/单体逻辑不把倒地者当作可命中目标。

### 5.2 队友攻击

- 只有 `AnyEnemy` 且命中白名单中的牌可以指向倒地队友。
- 卡面预览和实际扣条走同一套 `ModifyHpLostAfterOsty`/`AfterDamageReceived` 链。
- 默认开启多人伤害缩放：实际扣条 = `floor(伤害 / (人数 - 1))`；设置关闭后按原值。
- 攻击附带的灾厄由 `DownedDamageReport` 先报告缩放后的攻击值，`TryModifyPowerAmountReceived` 再按原值即时扣条，因此**派生灾厄 = 攻击数值**。
- 多段攻击牌通过 `BeforeCardPlayed` / `AfterCardPlayedLate` 延迟复活：复活条归零后只设置 `_revivePending`，整张牌（包括剩余攻击段与附带灾厄）结算结束才调用 `ReviveAsync`。
- 倒地目标不触发任何 Power 的 `BeforeDamageReceived` / `AfterDamageReceived` 受击反应（Thorns、FlameBarrier、Reflect、Impaled 等由 `DownedPowerReactionGuardPatch` 逐个跳过）；`DownedPower` 自己的扣条回调保留，复活后原版反应自动恢复。跳过的 async hook 会返回 `Task.CompletedTask`。

### 5.3 毒

- 毒牌允许把原生 `PoisonPower` 挂到倒地者身上。
- 上毒瞬间不扣条；在倒地者自己回合开始时由 `PoisonPower.Trigger` tick。
- `DownedPower.AfterDamageReceived` 识别无来源、`Unblockable | Unpowered` 的毒 tick，扣**原始毒层数**，不缩放、不扣 HP。
- `TryModifyPowerAmountReceived` 对负层数放行，确保毒层正常 -1；复活时移除 `PoisonPower`。
- 队友的 `ACCELERANT` 不增加倒地者的毒 tick（`TriggerCount` 只看对手）。

### 5.4 灾厄

- 直接灾厄牌：立即扣条，不挂 `DoomPower`，数值不缩放。
- 攻击附带灾厄：等 `DownedDamageReport` 报告后按攻击值扣条。
- 复活时移除 `DoomPower`。

## 6. 复活与真死

- 进入倒地时只清掉会重定向救援伤害的 Osty/Wuppy 宠物；PaelsLegion、Byrdpip、Byrdine 等保留。否则依赖宠物存活的遗物/卡牌会在回合或出牌钩子里抛 `NullReferenceException`（2026-12-17 的 `PaelsLegion.AfterSideTurnStart` 卡回合即由此引起）。

### 6.1 复活

`BarCurrent <= 0` 时：非卡牌来源立即复活；卡牌来源先设置 pending，整张牌结算结束后由 `DownedService.ReviveAsync`：

1. `ClearDowned()`；
2. 移除 `PoisonPower` / `DoomPower`；
3. 治疗到 `max(1, BarMax)`；
4. `RevivesThisCombat++`；
5. 挂 `ReviveExtraTurnPower`，保持 ready，由原版在玩家回合结束时开额外回合；
6. 移除 `DownedMarkerPower`，播放起身动画，刷新 UI。

### 6.2 真死

以下情况转真死，交给原版：

- 场上没有可救援的存活队友；
- 设置关闭“复活条下限 1”，且衰减到 0；
- 沙虫等 `Kill(force:true)` 绕过 `ShouldDie`。

## 7. 卡牌目标与牌堆

- 白名单按 DynamicVar：
  - `DamageVar` / `CalculatedDamageVar`；
  - `PowerVar<PoisonPower>` / `PowerVar<DoomPower>`；
  - 名称含 `Doom` 的计算变量；
  - `OstyDamageVar`（玩家宠物）。
- 排除纯 debuff/功能牌（`FEAR` 等）和 `HpLossVar`。
- 只支持“手动选择单体目标”的牌；`AllEnemies` / `RandomEnemy` / `AllAllies` 不进入。
- 倒地时不清空已有手牌/牌堆；`CardInsertBlockPatch` 只拦截**新生成牌/跨玩家进手牌**，保留同堆移动和已有牌消耗。
- 复活后不重建牌库；额外回合按原版正常抽 5 张。

## 8. UI

- `HealthBarPatch` 把倒地者血条前景改为紫色，label 显示 `BarCurrent/BarMax`。
- 左上角多人 HUD 通过 `UiRefresh.Refresh` 调 `NMultiplayerPlayerState.RefreshValues()` 同步。
- 复活条不显示原生毒/灾厄叠色；这是当前已知的 UI 简化，不影响玩法。
- 倒地者使用原版死亡动画，复活时 `StartReviveAnim()`。

## 9. 联机

- 所有状态变化都发生在所有 peer 都会执行的钩子中：`ShouldDie`、`AfterPreventingDeath`、`AfterDamageReceived`、`AfterSideTurnStart`、`CardPileCmd.Add`。
- `DownedPower` 用普通 Power 命令同步；自定义字段不单独走网络。
- 目标合法性由主机校验后广播。
- 五项 JMC 设置在 `StartRunLobby.BeginRunForAllPlayers` 前由主机生成内存快照并用 RitsuLib Sidecar 可靠消息广播；客机只保存本局快照，不改写本地 JMC 配置。客机无快照或主机广播失败时 `EffectiveEnabled=false`（fail-closed）；一局内锁定。
- 当前没有独立 resync 协议；断线重连属于已知缺口（J2）。

## 10. 可调参数（JmcModLib）

| 参数 | 默认 | 范围/说明 |
|---|---|---|
| 启用队友复活 | 开 | 总开关 |
| 复活条下限为 1 | 开 | 关闭后条降到 0 会真死 |
| 每回合衰减百分比 | 25 | 0–100，步进 1 |
| 多人伤害缩放 | 开 | 关闭后 3/4 人攻击按原值 |
| 复活上限惩罚百分比 | 50 | 0–100；第 n 次倒地上限 = `maxHp × ((100-p)/100)^n` |

联机局实际值以主机快照为准；本地 JMC 设置只用于单机/主机开局。

`Entry.TryRegisterJmcModLib` 使用**立即完成**注册；如果使用 deferred 模式而不调用 `Done()`，Config 特性不会被扫描，设置项不会加载。

## 11. 构建与发布约束

- 正式版不包含 `TestPilotLink`、`CombatLog` 或逐回合日志。
- 构建产物只包含 `TeamRevive.dll`、`TeamRevive.json`、`TeamRevive.pck`。
- 发布前运行 `src/ModUpload/verify.cmd TeamRevive`。
- 游戏版本：Slay the Spire 2 v0.115.0；依赖 RitsuLib >= 0.6.18、JmcModLib >= 1.10.0。

## 12. 剩余非阻塞验证

- E4：Buffer/Intangible/幸运补药与倒地条的交互定义；
- F16：非毒、无来源 `Unblockable+Unpowered` 伤害是否会被毒 tick 分支误判；
- J2：客机断线重连后的濒死状态恢复。
- 2026-12-17 已补测：主机设置覆盖客机本地值且不改写本地配置、多段攻击延迟复活、倒地者荆棘/火焰屏障不反伤。
