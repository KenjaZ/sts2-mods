# 文案使用分级 / Text Usage Policy

文案总表有 142 条，全部在唯一表 `trade_ui`，但**不是每条都要接线**。这份文档定义哪些 key 真正显示、哪些只做 tooltip、哪些是 reserved，以及弹窗/提示的预算。

> **不要生成 `settings_ui.json` / `rest_site_ui.json`。** 同名文件会覆盖原版表，导致设置/休息处 UI 显示原始 key。休息处标题走 RitsuLib `IModRestSiteOptionCustomTitle`。

原则：

1. **能禁用就不弹窗**：没有目标、没有遗物、没有行动、正在交易、遗物不可交换——直接置灰/禁用，最多 tooltip。
2. **能一行就不开窗**：同稀有度、无同稀有度目标、不可交换、金币不足、价格变化——优先在交易窗口底部用一行提示。
3. **只有无法继续时才阻塞**：双方确认后的最终校验失败、断线/离开、邀请本身，才用弹窗或阻塞横幅。
4. **同一事件只出现一次**：状态行已经说了，就不再 Toast；Toast 已经说了，就不再弹窗。

---

## 1. 禁用态（不弹窗）

这些情况不产生错误文案，只改变 UI 状态：

| 场景 | UI 表现 | 可用 key |
|---|---|---|
| 没有可交换队友 | “交换”选项置灰/隐藏 | `OPTION_RELIC_TRADE.reasonNoPartner`（tooltip） |
| 没有可交换遗物 | “交换”选项置灰 | `OPTION_RELIC_TRADE.reasonNoRelic` |
| 单人模式 | 不显示“交换”选项 | `OPTION_RELIC_TRADE.reasonSingleplayer`（如需要） |
| 自己正在交易 | “交换”选项置灰 | `OPTION_RELIC_TRADE.reasonBusy` |
| 没有剩余行动 | “交换”选项置灰 | `OPTION_RELIC_TRADE.reasonNoAction` |
| 队友没有行动 | 队友置灰、不可选 | `TRADE_TEAMMATE_NO_ACTION`（tooltip） |
| 队友正在交易 | 队友置灰、不可选 | `TRADE_TEAMMATE_BUSY`（tooltip） |
| 队友没有可交换遗物 | 队友置灰、不可选 | `TRADE_TEAMMATE_NO_RELIC`（tooltip） |
| 队友没有同稀有度遗物 | 队友置灰或进入后列表为空 | `TRADE_TEAMMATE_NO_SAME_RARITY`（tooltip） |
| 遗物已用尽/融化/宠物/堆叠 | 遗物格置灰、不可选 | 统一用 `TRADE_HINT_UNTRADABLE`（窗口底部一行） |
| 不同稀有度 | 确认按钮禁用 | `TRADE_HINT_SAME_RARITY`（一行） |
| 对方没有同稀有度 | 对方列表为空，确认禁用 | `TRADE_HINT_TARGET_NO_SAME_RARITY`（一行） |
| 金币不足 | 价格行变红，确认禁用 | `TRADE_ERROR_NOT_ENOUGH_GOLD` / `TRADE_ERROR_PARTNER_NOT_ENOUGH_GOLD`（单行） |

> 这些场景**不要**再配 `TRADE_ERROR_NO_PARTNER` 之类的错误弹窗；没有可点的入口时，玩家看不到弹窗。

---

## 2. 行内提示（最多一行）

交易窗口底部只保留**一条**提示，按优先级显示：

1. 金币不足 / 队友金币不足
2. 同稀有度限制 / 对方没有同稀有度
3. 没有可交换遗物
4. 灰色遗物不可交换
5. 请选择一件遗物
6. 双方确认后才会交换（默认提示）
7. 价格规则 / 行动消耗（可放 footer，不参与优先级）

对应 key：

- `TRADE_HINT_SAME_RARITY`
- `TRADE_HINT_TARGET_NO_SAME_RARITY`
- `TRADE_HINT_NO_TRADABLE`
- `TRADE_HINT_UNTRADABLE`
- `TRADE_HINT_SELECT_ONE`
- `TRADE_HINT_BOTH_CONFIRM`
- `TRADE_HINT_ACTION_COST`
- `TRADE_HINT_PRICE_RISES`
- `TRADE_HINT_TENT`
- `TRADE_HINT_TARGET_BUSY`
- `TRADE_ERROR_NOT_ENOUGH_GOLD` / `TRADE_ERROR_PARTNER_NOT_ENOUGH_GOLD`（单行显示）

不要同时显示两条以上；如果多个条件同时不满足，只显示优先级最高的那条。

---

## 3. 阻塞提示（只有这些才弹窗/横幅）

| 场景 | 触发 | key |
|---|---|---|
| 邀请 | 对方收到邀请，必须接受/拒绝 | `TRADE_INVITE_*` |
| 双方确认后交易后重复 | 主机最终校验失败 | `TRADE_ERROR_POST_TRADE_DUPLICATE` |
| 双方确认后价格变化且付不起 | 主机最终校验失败 | `TRADE_ERROR_NOT_ENOUGH_GOLD` / `TRADE_ERROR_PARTNER_NOT_ENOUGH_GOLD` |
| 断线 | 交易中一方断线 | `TRADE_ERROR_DISCONNECTED` |
| 对方离开 | 交易中一方离开休息处 | `TRADE_ERROR_DISCONNECTED`（合并） |
| 主机拒绝/状态过期 | 主机校验失败、旧消息 | `TRADE_ERROR_HOST_REJECTED` / `TRADE_ERROR_STALE` |
| 内部错误 | 无法继续 | `TRADE_ERROR_INTERNAL` |
| 操作超时 | 邀请/确认/提交超时 | `TRADE_ERROR_TIMEOUT`（或状态行） |

建议：最终校验失败优先用**交易窗口内的阻塞横幅**，点“知道了”后回到选择状态，不必再叠一个系统弹窗。

---

## 4. Toast（只保留三类）

| 事件 | key | 说明 |
|---|---|---|
| 交换成功 | `TRADE_TOAST_SUCCESS` | 可以同时关闭窗口 |
| 主动取消 | `TRADE_TOAST_CANCELLED` | 发起方主动取消时 |
| 断线 | `TRADE_TOAST_DISCONNECTED` | 与阻塞提示二选一，不要重复 |

以下事件**不弹 Toast**，用状态行/行内提示即可：

- 对方拒绝 → `TRADE_STATUS_DECLINED`
- 超时 → `TRADE_STATUS_TIMEOUT`
- 价格更新 → `TRADE_STATUS_PRICE_UPDATED`
- 邀请已发送 → `TRADE_STATUS_WAITING_ACCEPT`
- 已应用主机设置 → 设置页说明 `TRADE_SETTINGS_HOST_ONLY`
- 对方离开 → 合并到断线/状态行

对应 reserved Toast：`TRADE_TOAST_DECLINED`、`TRADE_TOAST_TIMEOUT`、`TRADE_TOAST_PRICE_UPDATED`、`TRADE_TOAST_LEFT`、`TRADE_TOAST_INVITE_SENT`、`TRADE_TOAST_HOST_SETTINGS`。

---

## 5. 实际接线清单

### 核心（wired）

- 休息处：`OPTION_RELIC_TRADE.name` / `.description` / `.descriptionFree` / `.descriptionDisabled`
- 交易窗口：`TRADE_WINDOW_*`、`TRADE_PARTNER_*`、`TRADE_COLUMN_*`、`TRADE_MY_OFFER`、`TRADE_THEIR_OFFER`、`TRADE_PRICE_*`、`TRADE_GOLD_UNIT`、`TRADE_SECONDS_FORMAT`、`TRADE_LABEL_OFFER/RECEIVE/TIMER/SELECTED/EMPTY/WAITING/CONFIRMED`
- 状态：`TRADE_STATUS_*`（14 条）
- 按钮：`TRADE_BUTTON_*`（6 条）
- 邀请：`TRADE_INVITE_*`（7 条）
- 队友：`TRADE_TEAMMATE_IDLE/RESTING/SMITHING/MENDING/TRADING/DONE/CAN_CONTINUE` + `TRADE_TEAMMATE_SELECT_PROMPT/SELECT_HINT`
- 设置：`TRADE_SETTINGS_*`（12 条）
- 阻塞错误：`TRADE_ERROR_POST_TRADE_DUPLICATE`、`TRADE_ERROR_NOT_ENOUGH_GOLD`、`TRADE_ERROR_PARTNER_NOT_ENOUGH_GOLD`、`TRADE_ERROR_DISCONNECTED`、`TRADE_ERROR_HOST_REJECTED`、`TRADE_ERROR_STALE`、`TRADE_ERROR_INTERNAL`、`TRADE_ERROR_TIMEOUT`
- Toast：`TRADE_TOAST_SUCCESS`、`TRADE_TOAST_CANCELLED`、`TRADE_TOAST_DISCONNECTED`

### Tooltip / 一行（wired but low-priority）

- `OPTION_RELIC_TRADE.reason*`（禁用 tooltip）
- `TRADE_TEAMMATE_NO_ACTION`、`TRADE_TEAMMATE_NO_RELIC`、`TRADE_TEAMMATE_NO_SAME_RARITY`、`TRADE_TEAMMATE_BUSY`、`TRADE_TEAMMATE_OFFLINE`
- `TRADE_HINT_*`（wired 子集；`TRADE_HINT_POST_TRADE_DUPLICATE` 除外，用 blocking error）
- `TRADE_TOOLTIP_*`（遗物/规则 tooltip）

### Reserved（先保留，不接线）

这些 key 留在表里方便以后扩展，但当前 UI 不显示：

- `TRADE_ERROR_NO_PARTNER`
- `TRADE_ERROR_NO_RELIC`
- `TRADE_ERROR_TARGET_NO_RELIC`
- `TRADE_ERROR_SAME_RARITY`
- `TRADE_ERROR_TARGET_NO_SAME_RARITY`
- `TRADE_ERROR_USED_UP`
- `TRADE_ERROR_MELTED`
- `TRADE_ERROR_PET`
- `TRADE_ERROR_STACKABLE`
- `TRADE_ERROR_PRICE_CHANGED`
- `TRADE_ERROR_BUSY_SELF`
- `TRADE_ERROR_BUSY_TARGET`
- `TRADE_ERROR_NO_ACTION_SELF`
- `TRADE_ERROR_NO_ACTION_TARGET`
- `TRADE_ERROR_TARGET_LEFT`
- `TRADE_ERROR_VALIDATION`（兜底，可只写日志）
- `TRADE_HINT_POST_TRADE_DUPLICATE`（用 `TRADE_ERROR_POST_TRADE_DUPLICATE` 即可）
- `TRADE_TOAST_DECLINED`
- `TRADE_TOAST_TIMEOUT`
- `TRADE_TOAST_PRICE_UPDATED`
- `TRADE_TOAST_LEFT`
- `TRADE_TOAST_INVITE_SENT`
- `TRADE_TOAST_HOST_SETTINGS`
- `TRADE_LABEL_USED_UP`
- `TRADE_LABEL_MELTED`
- `TRADE_LABEL_PET`
- `TRADE_LABEL_STACKABLE`

---

## 6. 提示预算

- 交易窗口：**1 条状态行 + 1 条底部提示**，不再叠第三条。
- 同一时间：**最多 1 个模态**（邀请或阻塞错误）。
- 同一事件：状态行、Toast、弹窗三者只选一个。
- 遗物不可交换：只置灰 + 一行通用提示，不逐件弹窗/逐件说明。
- 没有入口的场景（无队友、无遗物、无行动）：只禁用选项，不弹错误。
- 错误优先级高于普通提示；多个错误只显示最靠前的一条。

---

## 7. 开发约定

- 实现时以本文件的 **wired** 列表为准，reserved key 不接线。
- `TradeError` 枚举可以保留全部值用于日志/协议，但 UI 只映射 wired 的 error key。
- 新增文案前先问：这个场景玩家真的能看到吗？能用禁用态/一行提示解决吗？如果答案是“能”，就不要加弹窗和 Toast。
- 本地化表保持“先写着”可以，但代码里不要因为表里有 key 就全部调用。
