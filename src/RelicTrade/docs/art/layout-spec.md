> **注意**：这里是设计稿/尺寸参考，部分文本槽位（状态行、Toast、队友状态、设置页说明）尚未全部实现。实际 UI/资源调用以 `../development/ui-and-assets.md` 和 `TradeUi.cs` 为准。

# Relic Trade · UI 布局与文本槽位规格

配套文件：

- 无字布局稿：`trade_window_layout.png`、`invite_popup_layout.png`、`rest_site_layout.png`
- 运行时无字素材：`option_relic_trade.png`、`icon_swap.png`、`slot_relic*.png`、`panel_trade_9patch.png`、`button_confirm.png`、`button_cancel.png`、`divider.png`
- 文案总表：[../localization/RelicTrade-strings.txt](../localization/RelicTrade-strings.txt)
- 文案使用分级：[../localization/usage.md](../localization/usage.md)

> 所有图片都不含文字。布局稿里的金色/棕色条是**文本占位条**，不是文案；运行时用 `Label` / `RichTextLabel` 按 key 填字。

---

## 1. 参考画布

| 项 | 值 |
|---|---|
| 交易窗口参考尺寸 | 1600 × 900 |
| 邀请弹窗参考尺寸 | 900 × 520 |
| 休息处参考尺寸 | 1200 × 460 |
| 设计基准 | 1600×900，实际 UI 按锚点/缩放适配 |
| 字体（预览） | 中文：微软雅黑 Bold；英文：Bahnschrift |
| 运行时字体 | 使用游戏原版字体/本地化系统 |

英文通常比中文宽 **1.3–1.8 倍**；下面的宽度已按参考字体测量，并预留约 15–20% 安全余量。

---

## 2. 交易窗口文本槽位

| 区域 | key | 字号 | 推荐最大宽度 | 行数 | 对齐/溢出 |
|---|---|---:|---:|---:|---|
| 小标题 | `TRADE_WINDOW_SUBTITLE` | 13 | 260px | 1 | 左对齐；超长省略 |
| 主标题 | `TRADE_WINDOW_TITLE` | 44 | 360px | 1 | 左对齐；不换行 |
| 副标题 | `TRADE_WINDOW_SUBTITLE` | 13 | 260px | 1 | 左对齐 |
| “正在与” | `TRADE_PARTNER_LABEL` | 13 | 80px | 1 | 左对齐 |
| 队友名 | `{PlayerName}` | 18 | 180px | 1 | 左对齐；超过 18 字符省略 |
| 左栏标题 | `TRADE_COLUMN_PARTNER_RELICS` | 18 | 180px | 1 | 居中 |
| 右栏标题 | `TRADE_COLUMN_MY_RELICS` | 18 | 180px | 1 | 居中 |
| 上方选择标签 | `TRADE_MY_OFFER` | 12 | 140px | 1 | 居中 |
| 下方选择标签 | `TRADE_THEIR_OFFER` | 12 | 140px | 1 | 居中 |
| 价格标题 | `TRADE_PRICE_LABEL` | 14 | 120px | 1 | 左对齐 |
| 总价 | `TRADE_PRICE_TOTAL` | 30 | 120px | 1 | 左对齐 |
| 每人份额 | `TRADE_PRICE_EACH` | 12 | 120px | 1 | 左对齐 |
| 状态行 | `TRADE_STATUS_*` | 16 | 480px | 2 | 居中；`WordSmart` 换行 |
| 状态副行 | `TRADE_HINT_*` | 10 | 480px | 1 | 居中；超长省略 |
| 底部提示 | `TRADE_HINT_*` | 10 | 900px | 1 | 左对齐；超长省略 |
| 按钮 | `TRADE_BUTTON_*` | 19 | 180px | 1 | 居中；不换行 |
| 倒计时 | `TRADE_SECONDS_FORMAT` | 12 | 100px | 1 | 右对齐 |

### 实测宽度（参考字体）

| 文案 | ZH | EN |
|---|---:|---:|
| 主标题 | 176px | 222px |
| 副标题（tracking 4.5） | 79px | 224px |
| 栏标题 | 72px | 152px |
| 状态行 | 111px | 287px |
| 底部提示 | 140px | 214px |
| 按钮 | 38px | 68px |
| 价格 | 167px | 161px |
| 队友状态 | 60px | 70px |

结论：按 1600×900 参考画布，当前槽位宽度足够；英文状态行最长约 287px，仍可放在 480px 状态区，必要时两行。

---

## 3. 邀请弹窗文本槽位

| 区域 | key | 字号 | 推荐最大宽度 | 行数 |
|---|---|---:|---:|---:|
| 标题 | `TRADE_INVITE_TITLE` | 30 | 300px | 1 |
| 正文 | `TRADE_INVITE_BODY` | 16 | 700px | 2 |
| 价格 | `TRADE_INVITE_PRICE` | 14 | 700px | 1 |
| 倒计时 | `TRADE_INVITE_TIMER` | 12 | 300px | 1 |
| 按钮 | `TRADE_BUTTON_ACCEPT` / `DECLINE` | 19 | 200px | 1 |

正文包含 `{PlayerName}`；玩家名过长时先截断到 18–20 字符并加省略号，避免把价格/倒计时挤下去。

---

## 4. 休息处选项文本槽位

| 区域 | key | 字号 | 推荐最大宽度 | 行数 |
|---|---|---:|---:|---:|
| 选项标题 | `OPTION_RELIC_TRADE.name` | 19 | 160px | 1 |
| 选项副标题 | `OPTION_RELIC_TRADE.description` / `.descriptionFree` | 11 | 160px | 1 |
| 禁用描述 | `OPTION_RELIC_TRADE.descriptionDisabled` | 11 | 160px | 1 |

原版 `RestSiteOption` 的标题/描述在按钮下方；如果实际按钮更窄，优先缩短文案，不要缩小到 9px 以下。

---

## 5. 队友列表 / 设置

| 区域 | key | 字号 | 最大宽度 | 行数 |
|---|---|---:|---:|---:|
| 队友状态 | `TRADE_TEAMMATE_*` | 12 | 100px | 1 |
| 选择提示 | `TRADE_TEAMMATE_SELECT_PROMPT` | 16 | 260px | 1 |
| 选择限制 | `TRADE_TEAMMATE_SELECT_HINT` | 11 | 320px | 2 |
| 设置项名称 | `TRADE_SETTINGS_*` | 16 | 360px | 1 |
| 设置项说明 | `TRADE_SETTINGS_*_DESC` | 12 | 420px | 2 |

设置说明英文可能到 400px 左右（例如价格步长说明），**允许两行**，不要强制单行。

---

## 6. 文本实现规则

1. **不把文字画进贴图**：按钮、面板、图标、遗物格都是无字素材；文字用 `Label` / `RichTextLabel`。
2. 状态行、邀请正文、设置说明用 `AutowrapMode.WordSmart`，最多 2 行；超出后省略或缩短文案。
3. 按钮文字不换行；`TextOverrunBehavior` 用省略号，不要缩小字号到不可读。
4. 玩家名统一截断：超过 18–20 字符加 `…`；不要让它挤占价格/倒计时。
5. 中英文共用同一套槽位；英文按 1.3–1.8 倍宽度预留，必要时优先换行而不是缩小字号。
6. 同一时间只显示一条状态行 + 一条底部提示；不要堆叠多条。

---

## 7. 遗物图标

- **不单独提供遗物图标资产**。
- 运行时直接使用游戏内 `RelicModel` 的图标（原版 `NRelic`/`RelicInventory` 的取图方式）。
- 布局稿里的遗物格是空槽；实际 UI 把原版图标放进 `slot_relic.png` / `slot_relic_selected.png`。
- 不可交易状态用原版图标的灰度/降低透明度表示，不额外画“不可用”图标。

---

## 8. 9-patch / 尺寸

| 素材 | 尺寸 | 用法 |
|---|---|---|
| `option_relic_trade.png` | 256×256 | 休息处选项图标，缩放到 64/96/128 |
| `icon_swap.png` | 256×256 | 交换箭头/提示 |
| `slot_relic.png` | 160×160 | 遗物格 |
| `slot_relic_selected.png` | 160×160 | 选中遗物格 |
| `panel_trade_9patch.png` | 512×512 | 9-patch 面板，建议 margin 48 |
| `button_confirm.png` | 320×88 | 确认按钮底图，无字 |
| `button_cancel.png` | 320×88 | 取消按钮底图，无字 |
| `divider.png` | 640×64 | 分隔线，可横向拉伸 |

---

## 9. 文本适配检查

`measure_text.py` 用参考字体测量了关键文案宽度；改文案或改字号后可以重新跑：

```powershell
python docs\art\measure_text.py
```

检查重点：

- 英文标题/状态行/设置说明是否超过推荐宽度；
- 邀请正文在最长玩家名下的宽度；
- 按钮文字是否仍能单行放下；
- 设置说明是否允许两行。

游戏内字体与预览字体不同，最终以实际 UI 截图为准；这份规格给出的是安全预算。
