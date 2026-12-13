# 当前玩法与规则（合并版）

> 本文合并了早期《玩法 v5》和《实现规格 v1》，并按当前 `0.1.0` 实际实现修正。  
> 与旧文档冲突时，以本文和代码为准。

## 1. 范围

- 联机休息处，两名玩家各选一件遗物交换。
- 支持 2–8 人；原生 2–4 人，5–8 人需要 Multiplayer Limit Break 等人数上限 Mod。
- 只交换遗物；不交换金币、卡牌、药水。
- 不做赠送、代付、拍卖、交易行、跨局交易。
- 交易只发生在休息处。
- 规则不按玩家做平衡修正；只处理会导致报错/丢状态的技术问题。

## 2. 休息处与行动

### 没有帐篷

选择任意一个休息选项成功后，游戏原版 `ShouldDisableRemainingRestSiteOptions` 会清空该玩家剩余选项；本次休息处只能行动一次。

### 有帐篷（MiniatureTent）

只移除本次选中的选项，其他选项保留；可以继续使用剩余的休息/锻造/愈合/交换。

### 交换选项

- 每个玩家一个“交换”选项。
- 默认交易成功后交换选项被消耗。
- `Unlimited trades` 开启时，交易成功后尝试重新加入交换选项：
  - 无帐篷：随后仍被原版清空，不能重复；
  - 有帐篷：保留，可以继续交易。
- “无限交易”只让交换选项不被消耗，不额外给行动次数。

## 3. 发起与接受

1. 玩家点击“交换”。
2. 打开队友选择界面（2 列网格，一屏 4 行 = 8 格；队友更多时可滚动）。
3. 选择队友，发送邀请。
4. 目标弹出接受/拒绝，30 秒未响应取消。
5. 接受后双方进入交易界面。
6. 拒绝、超时、断线、离开休息处、期间选择其他选项：取消，不扣钱、不消耗行动、遗物不变。

### 队友显示

所有队友都显示，不再提前过滤。不能交易时置灰，并在卡片上方显示原因：

- 正在交换中
- 没有剩余行动
- 没有可交换遗物
- 金币不足（需要 N）

卡片使用游戏平台昵称（`PlatformUtil.GetPlayerNameRaw`），不是 `Player <NetId>`。

### 两人同时邀请

先到主机的邀请获胜：

- 第一笔保持；
- 后到方自己的 outgoing session 被取消；
- 第一笔邀请重新发送给后到方，避免 accept 被 abort 一起关掉；
- abort 按 `TradeId` 过滤，旧 abort 不能关闭新交易。

## 4. 交易界面

- 左：队友遗物图标格；
- 中：我的选择/对方选择 + 循环箭头总价；
- 右：我的遗物图标格；
- 下：状态/提示/取消/确认。

规则：

- 遗物格只显示图标，不显示名称/稀有度；
- 边框按稀有度；
- 排序：初始 → 先古 → 事件 → 商店 → 稀有 → 罕见 → 普通；
- 已确认的一方变成金边 + 逆光；
- 中间循环箭头显示总价；
- 双方选择同稀有度后才能确认。

## 5. 可交换遗物

硬性排除：

```csharp
Rarity == None
IsMelted
IsUsedUp
SpawnsPets
IsStackable
```

允许：

- Starter / Common / Uncommon / Rare / Shop / Event / Ancient；
- 同稀有度之间交换；
- 有拾取效果的遗物（会再次触发拾取效果）；
- 未融化的蜡质遗物。

不因为“对方当前已拥有”而置灰；同款互换允许。

## 6. 交易后重复

主机在双方确认后按“交易后的列表”判断：

```text
A 结果 = A 当前遗物 - A 给出 + B 给出
B 结果 = B 当前遗物 - B 给出 + A 给出
```

任一结果出现重复 `ModelId`，取消交易，不扣钱、不换遗物。  
A 给 X、B 给 X 是允许的（各自仍只有一件 X）。

## 7. 遗物转移

当前实现：

```text
ToSerializable 快照
→ RelicCmd.Remove 双方旧遗物
→ RelicModel.FromSerializable 创建新实例
→ ObtainDetached 加入新主人（不 await AfterObtained）
→ 双方扣金币
```

- 旧计数随 `Props` 保留。
- 拾取效果按原版再次触发。
- `Girya` 旧 `TimesLifted` 保留。
- `PumpkinCandle` 旧 `KindleCount` 带入后再按原版 +5（例如 2→7）。
- `FloorAddedToDeck` 由 `Obtain` 按当前层更新。
- 遗物追加到新主人列表末尾，不保持原位置。

### 玩具盒/木札

`AfterObtained` 会弹奖励选择。当前不能 await 它，否则交易窗挡住奖励 UI，Commit 卡死。

处理：

- 先关闭交易 UI；
- `RelicCmd.Obtain` 在第一次 await 前已经把遗物加入；
- 不等待后续 `AfterObtained`；
- 奖励 UI 自己弹出，Commit 继续广播。

这是测试版权衡；正式版应把“遗物入包”和“拾取效果完成”分开跟踪。

## 8. 价格

公式：

```text
price = basePrice + priceStep * tradeCount
share = price / 2
```

- `price` 是总价，双方各付一半。
- `basePrice`/`priceStep` 由 JmcModLib 配置，10 的倍数（slider 步长 10）。
- 默认 `50 / 50`，所以第一笔总价 50、每人 25。
- `PriceEnabled=false` 时 `ComputePrice` 返回 0；`tradeCount` 仍增加。
- `tradeCount` 是**全队共享的当前 run 计数**，只在成功 Commit 后 +1。
- 取消/拒绝/超时/断线/校验失败不加。
- **当前实现不把 `tradeCount` 写进存档**：新 run/重新进入 run 状态时 `ResetForRun` 会归零。旧规格里“读档继续”是计划，不是现状。
- 价格以主机配置为准；客机 UI 使用 `start`/`state` 下发的 `Price/Share`。
- **价格实时生效**：交易进行中如果另一对玩家先完成交易，`tradeCount` 变化后主机在 Commit 时按当时价格结算；每台客户端收到 `commit`（广播给全体）后同步 `TradeCount`，交易窗与顶部指示器一起刷新到新价格。
- 顶部状态栏常驻“循环箭头 + 下次交易总价”指示器，仅联机 run 显示；单人不可交易，不显示。


## 9. 设置

JmcModLib 配置（`设置 → 模组设置 → Relic Trade`）：

| 设置 | 默认 | 说明 |
|---|---|---|
| Enable trade price | 开 | 关闭时总价 0 |
| Base price | 50 | 0–200，step 10 |
| Price increase | 50 | 0–100，step 10 |
| Unlimited trades | 关 | 有帐篷时交易成功后重加交换选项 |

实际结算以主机配置为准；客户端设置不参与结算。

## 10. 联机一致性

- 主机权威：邀请、价格、选择校验、重复校验、Commit。
- 客机只发选择/确认和响应。
- `RelicCmd`/`PlayerCmd` 只改本地；每个 peer 都执行同一份 Commit。
- 主机 Commit 串行化（`CommitGate`）。
- 允许两对玩家同时交易；提交按顺序，后提交的按增加后的 `tradeCount` 计价。
- 当前消息 kind：

```text
invite_request, invite, invite_response, start,
selection, state, commit, abort
```

### 当前实现没有的内容

旧实现规格里以下内容**没有实现**，不要当成现状：

- `TradeJoin` / `TradeAck` / `TradeQuote`；
- `TradeProtocol` / `RelicTransferService` 独立类；
- `TradeError` 枚举（实际用 reason 字符串）；
- `NTargetManager` / `MendRestSiteOption` 共用左侧队友列表（实际是自绘 2×4 选择器）；
- `settings_ui` / `rest_site_ui` 表（实际只有 `trade_ui`）；
- 10 秒提交超时、`Validating` 状态；
- 队友状态列表（空闲/休息中/锻造中/交换中/已结束/可继续行动）的完整 UI；
- Toast/错误弹窗体系；
- `tradeCount` 读档持久化。

## 11. 超时

当前实际：

- 邀请：30 秒；
- 选择/确认：60 秒。

超时按取消处理，不扣钱/不换遗物。没有独立的 10 秒提交超时。

## 12. 非目标

- 赠送/代付；
- 金币、卡牌、药水交易；
- 拍卖、交易行、历史 UI；
- 保持遗物位置；
- Circlet/可堆叠遗物交换；
- 宠物遗物转移；
- 为平衡性修改拾取效果。

## 13. 当前未完成/风险

- Commit 没有 ACK/回滚；客机应用失败仍按成功完成。
- 4 人两对并发、8 人 UI 未完整验证。
- 拾取效果是 detached，错误只记录。
- `tradeCount` 不持久化。
- 休息处 UI 清理与刷新是异步竞态，已加延迟刷新，仍需复测。
- 双方同时邀请的 collision 逻辑是最新源码，需真实联机验证。

实现细节见 [../development/architecture.md](../development/architecture.md)。
