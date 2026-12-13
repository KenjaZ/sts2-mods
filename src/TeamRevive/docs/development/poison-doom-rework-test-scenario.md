# 毒/灾厄改版测试场景（已实现并测试）

> 状态：已实现；U1–U7、U9 已通过；U8（非毒无来源伤害）未单独实测，仍有 props+PoisonPower 误判风险。
> 关联：[test-plan.md](test-plan.md)、[WikiIndex/README.md](../../WikiIndex/README.md)

## 1. 改版目标

### 1.1 不再缩放毒/灾厄

- **直接毒牌**：卡面 5 就是 5，2/3/4 人都不缩放。
- **直接灾厄牌**：卡面 66 就是 66，2/3/4 人都不缩放。
- **攻击直伤**：仍按 `TeamScale` 缩放。
- **攻击附带的灾厄**：仍与攻击数值一致，随攻击缩放而缩小。

> 原 A12 的“毒/灾厄 3/4 人卡面缩放”要求作废；新 A12 改为验证“毒/灾厄不缩放、攻击附带灾厄随攻击缩放”。

### 1.2 毒改成原生叠毒 + 回合开始结算

- 毒允许挂到倒地队友身上，不立即折算成条。
- 毒在 `PoisonPower.AfterSideTurnStart`（倒地者自己的回合开始）触发。
- 触发时只扣救援条，不扣 HP；未复活时毒层数正常 -1。
- 复活时清除该玩家身上的**所有毒和灾厄**，不保留。
- 灾厄仍保持现在的“打上去立即折算成条，不挂灾厄”。

## 2. 实现拆解（供评审，不在本轮开工）

### 2.1 直接毒/灾厄不缩放

- `TryModifyPowerAmountReceived`：
  - `PoisonPower` + 倒地目标 + 队友施加 → `modifiedAmount = amount`，允许挂毒。
  - `DoomPower` + 倒地目标 + 队友施加 → 立即扣条，`modifiedAmount = 0`，不再 `TeamScale`。
- `DownedDamageReport`：
  - 把“攻击打出的报告伤害”从 `IntendedHpLoss` 改为 `TeamScale(IntendedHpLoss)`；
  - 这样 `BlightStrike`/`ReaperForm` 拿到的 `TotalDamage` 已经是缩放后的值，`TryModify` 不再二次缩放；
  - 直接灾厄牌没有报告，保持原值。
- 派生灾厄只要求“等于攻击数值”，不再做任何额外倍率处理；攻击数值本身已由 `TeamScale` 缩放。

### 2.2 毒 tick 扣条

`PoisonPower.Trigger` 的伤害参数是：

```text
Unblockable | Unpowered
dealer = null
cardSource = null
```

当前 `AfterDamageReceived` 在 `cardSource == null` 时直接返回，所以毒不会扣条。新增分支：

```text
target 是倒地者
props 含 Unblockable + Unpowered
dealer/cardSource 都为 null
target 身上有 PoisonPower
→ 用 IntendedHpLoss 扣条（不缩放）
→ 不扣 HP
→ AddRescueDamage，弹数字
```

风险：需要避免把其它“无来源不可格挡伤害”误判为毒；测试中要覆盖 `Toxic`/`Royal Poison` 等非毒来源。

### 2.3 复活与数字

- `DrainAsync` 已经在条归 0 时调用 `ReviveAsync`；
- `ReviveAsync` 会治疗到 `BarMax`、清濒死、挂 `ReviveExtraTurnPower`；
- 毒 tick 的数字走现有的 300ms 累计，显示本次扣条总值；
- 复活时 `ReviveAsync` 需要额外移除 `PoisonPower` 和 `DoomPower`；
- **风险**：毒 tick 正在 `PoisonPower.Trigger` 内，`ReviveAsync` 若在此时移除 `PoisonPower`，Trigger 返回后还会对已移除的 power 调 `PowerCmd.Decrement(this)`，需要实测是否报错/残留；如不安全，改为 tick 结束后清毒，但必须在同一回合内完成。
- 敌人给我方上毒在当前游戏中不存在；仍保持“只有队友施加的毒”生效。

## 3. 测试场景

### U1 直接毒（2 人）

- 1002 倒地，bar 80/80；
- 1001 打出 `DEADLY_POISON`（5 层）；
- 预期：
  - 打出瞬间 bar 不变；
  - 1002 获得 `PoisonPower=5`，HP 仍 1；
  - 下一次 1002 回合开始时，毒触发 5，bar 80→75；
  - 毒 5→4；HP 仍 1；
  - 显示数字 5。

### U2 直接灾厄（2 人）

- 1001 打出 `DEATH`（66 层）；
- 预期：
  - 立即扣条 66，不挂灾厄；
  - 显示数字 66；
  - 卡面/aim 都是 66。

### U3 毒/灾厄不缩放（3/4 人）

- 3 人：
  - 直接 `DEADLY_POISON`：卡面 5、毒 5，tick 扣 5（不是 2）；
  - 直接 `DEATH`：卡面 66、立即扣 66（不是 33）。
- 4 人：
  - `DEADLY_POISON` 5 扣 5；
  - `DEATH` 66 扣 66。
- 预期：毒/灾厄卡面与实际一致，不再出现 A12 的 5/2、66/33 卡面错位。

### U4 攻击附带灾厄 = 攻击数值（3/4 人）

- 3 人 `BLIGHT_STRIKE`：攻击直伤 4 + 派生灾厄 4 = **8**。
- 4 人 `BLIGHT_STRIKE`：攻击直伤 3 + 派生灾厄 3 = **6**。
- 3 人 `REAPER_FORM` + 打击：3 + 3 = **6**。
- 4 人：2 + 2 = **4**。
- 预期：攻击伤害按 `TeamScale`；派生灾厄只等于该攻击数值，不再额外乘任何倍率，不出现双重缩放或只缩一半。

### U5 攻击附带毒/直接毒混合

- 2 人 `POISONED_STAB`：
  - 攻击直伤 6 立即扣；
  - 毒 3 挂上，下一次回合开始扣 3；
  - 总计 9，但分两个时间点。
- 3 人 `POISONED_STAB`：
  - 攻击直伤 3 立即扣；
  - 毒 3 不缩放，下一回合扣 3；
  - 总计 6。

### U6 毒把救援条打空

- 1002 倒地，先把 bar 压到 5/80；
- 给 1002 挂 5 层毒；
- 下一次 1002 回合开始，毒 tick 5 → bar 0：
  - 1002 正常复活（`downed=false`、hp=barMax、复活次数+1）；
  - 获得额外回合，当前回合 ready/按钮状态正常；
  - 不出现二次复活/卡死；
  - **复活后 `PoisonPower` 和 `DoomPower` 都从 1002 身上移除**；
  - 下一回合不再 tick 毒，毒图标消失；
  - 记录 `PoisonPower.Trigger` 在移除后调用 `Decrement` 是否报错；如有错误，改为 tick 后清毒。

### U7 触媒（Accelerant）

- 1001 打出 `ACCELERANT`（触媒，中毒额外触发一次）；
- 再给 1002 挂毒；
- 预期：
  - 1002 的毒 tick 仍只触发 **1 次**；
  - 因为 `PoisonPower.TriggerCount` 只看毒 owner 的对手；队友不是对手，队友的触媒不生效。
- 如果毒在 1001 自己身上，再由 1001 的触媒影响，属于另一条路径，不在本场景。

### U8 非毒无来源伤害不应被误判

- `Toxic`/`Royal Poison`/其它 `Unblockable | Unpowered`、`dealer/cardSource=null` 的伤害；
- 预期：不因为“目标身上有毒”就误扣救援条；只扣真正的毒 tick。
- 如果初版用 props+PoisonPower 判断，必须记录实际结果；必要时改为 `PoisonPower.Trigger` 专用标记。

### U9 数字与 UI

- 直接灾厄：立即数字 66；
- 直接毒：挂毒时不弹数字，tick 时弹 5；
- 攻击附带毒/灾厄：总扣条数字按动作累计；
- 左上角 HUD 仍同步；
- 毒层数/图标显示正常。

## 4. 验收标准

- U1–U5 数值与预期一致；
- U6 能正常复活且只复活一次，额外回合正常；
- U7 队友触媒不增加倒地者的毒 tick；
- U8 无误扣；
- U9 数字/UI 不回归；
- 2 人无 divergence；3/4 人只测本场景需要的数值，不要求全量回归。

## 5. 已确认

1. 复活时**不保留任何毒或灾厄**，`ReviveAsync` 清掉两者。
2. 当前游戏没有敌人给我方上毒的情况；仍只处理队友给毒。
3. “触媒”= `ACCELERANT`（中毒额外触发一次）；队友的触媒不影响倒地者，U7 验证。
4. 直接灾厄不缩放；攻击附带灾厄只等于攻击数值，不做额外倍率；U4 验证。
5. 毒 tick 要显示伤害数字，U9 验证。
