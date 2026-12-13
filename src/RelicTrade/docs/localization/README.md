# Relic Trade · 本地化文案

共 **142 条**，全部放在唯一的一张 Mod 表 `trade_ui`：

| 表 | 条数 | 用途 |
|---|---:|---|
| `trade_ui` | 142 | 休息处选项、交易窗口、邀请、队友状态、错误、提示、Toast、Tooltip、设置 |

> **重要：不要生成 `rest_site_ui.json` 或 `settings_ui.json`。** 这两个文件名和原版表同名，mod pck 会覆盖原版表，导致设置/休息处菜单显示原始 key。休息处标题改用 RitsuLib 的 `IModRestSiteOptionCustomTitle` 从 `trade_ui` 读取。

> **不是所有 key 都会接线。** 哪些只做禁用态/tooltip、哪些是 reserved、弹窗和提示的预算，见 [usage.md](usage.md)。开发时以 usage.md 的 wired 列表为准。

## 文件

| 文件 | 说明 |
|---|---|
| `RelicTrade-strings.txt` | **主文档**：`<KEY>` + `[ZH]` / `[EN]`，人读和后续加语言都以它为准 |
| `usage.md` | **使用分级**：哪些 key 接线、哪些只做 tooltip、哪些 reserved；弹窗/提示预算 |
| `zh.json` / `en.json` | 扁平 `key -> text`，可直接给本地化加载器 |
| `tables/trade_ui.zh.json` / `.en.json` | 唯一的 Mod 表，可直接放进 pck 的 `localization/<lang>/trade_ui.json` |
| `build_strings.py` | 生成脚本；**当前以它为源数据**，改完文案后重新运行，会同时更新 txt / JSON / tables |

> 如果你直接改 `RelicTrade-strings.txt`，JSON 不会自动同步；下次运行 `build_strings.py` 会覆盖 txt。建议改 `build_strings.py` 后重跑，或告诉我，我再补一个“从 txt 生成 JSON”的同步脚本。

## 格式

```text
<TRADE_ACCEPT>
[ZH]接受
[EN]Accept
```

- 每个 key 一行 `<KEY>`；
- 每种语言一行 `[XX]文案`；
- key 不随语言变化；新增语言只加一行，例如 `[JA]受け入れる`；
- 空行和 `#` 注释会被加载器忽略。

### 语言前缀映射

| 前缀 | 游戏 locale | 说明 |
|---|---|---|
| `[ZH]` | `zhs` | 简体中文 |
| `[EN]` | `eng` | 英文 |
| `[JA]` | `jpn` | 日文（示例，后续添加） |
| `[KO]` | `kor` | 韩文（示例，后续添加） |

> 新增语言时，key 不变，只在每条下面追加对应的 `[XX]` 行，并在 `build_strings.py` 里加一个 `lang` 字段。游戏实际 locale 代码以当前版本为准。

> 你示例里的 `TRADE_ACCEPT` / `TRADE_WAIT_OTHER_CONFIRM` 已按类别改成 `TRADE_BUTTON_ACCEPT` / `TRADE_STATUS_WAITING_OTHER_CONFIRM`；key 只影响代码引用，不影响文案内容。

## 表映射

- 所有 key → `trade_ui`（唯一表）。
- `OPTION_RELIC_TRADE.*` 也在 `trade_ui`：
  - `RelicTradeOption.CustomTitle` 通过 RitsuLib `IModRestSiteOptionCustomTitle` 返回 `trade_ui` 的标题；
  - `RelicTradeOption.Description` 直接从 `trade_ui` 读取。
- **禁止**创建 `localization/<lang>/settings_ui.json` 或 `rest_site_ui.json`；同名文件会覆盖原版表。
- `tables/` 里只保留 `trade_ui.zh.json` / `.en.json`。

## UI 文案槽位

### 休息处选项

| UI 元素 | key | 说明 |
|---|---|---|
| 选项标题 | `OPTION_RELIC_TRADE.name` | “交换” |
| 选项描述（有价格） | `OPTION_RELIC_TRADE.description` | `{Price}` / `{Share}` |
| 选项描述（免费） | `OPTION_RELIC_TRADE.descriptionFree` | 价格关闭时 |
| 选项禁用描述 | `OPTION_RELIC_TRADE.descriptionDisabled` | 不可点时 |
| 禁用原因 | `OPTION_RELIC_TRADE.reasonNoPartner` 等 | 见主文档 |

### 交易窗口

| UI 元素 | key |
|---|---|
| 标题 | `TRADE_WINDOW_TITLE` |
| 副标题 | `TRADE_WINDOW_SUBTITLE` |
| “正在与” | `TRADE_PARTNER_LABEL` |
| 队友名字兜底 | `TRADE_PARTNER_FALLBACK` |
| 左栏标题 | `TRADE_COLUMN_PARTNER_RELICS` |
| 右栏标题 | `TRADE_COLUMN_MY_RELICS` |
| 上方选择格 | `TRADE_MY_OFFER` |
| 下方选择格 | `TRADE_THEIR_OFFER` |
| 价格标题 | `TRADE_PRICE_LABEL` |
| 价格格式 | `TRADE_PRICE_FORMAT` / `TRADE_PRICE_FORMAT_FREE` |
| 每人份额 | `TRADE_PRICE_EACH` |
| 金币单位 | `TRADE_GOLD_UNIT` |
| 倒计时 | `TRADE_SECONDS_FORMAT` / `TRADE_LABEL_TIMER` |
| 状态行 | `TRADE_STATUS_*` |
| 按钮 | `TRADE_BUTTON_*` |
| 底部提示 | `TRADE_HINT_*` |
| 遗物格角标 | `TRADE_LABEL_USED_UP` / `TRADE_LABEL_MELTED` / `TRADE_LABEL_PET` / `TRADE_LABEL_STACKABLE` |

### 邀请弹窗

| UI 元素 | key |
|---|---|
| 标题 | `TRADE_INVITE_TITLE` |
| 正文 | `TRADE_INVITE_BODY`（`{PlayerName}`） |
| 价格 | `TRADE_INVITE_PRICE` |
| 倒计时 | `TRADE_INVITE_TIMER` |
| 按钮 | `TRADE_BUTTON_ACCEPT` / `TRADE_BUTTON_DECLINE` |

### 队友列表

| UI 元素 | key |
|---|---|
| 状态 | `TRADE_TEAMMATE_*` |
| 选择提示 | `TRADE_TEAMMATE_SELECT_PROMPT` |
| 选择限制 | `TRADE_TEAMMATE_SELECT_HINT` |

### 错误 / 提示

| UI 元素 | key |
|---|---|
| 错误提示 | `TRADE_ERROR_*` |
| 成功/取消 Toast | `TRADE_TOAST_*` |
| 遗物 Tooltip | `TRADE_TOOLTIP_*` |

### 设置

| UI 元素 | key |
|---|---|
| 分组标题 | `TRADE_SETTINGS_SECTION` |
| 价格开关 | `TRADE_SETTINGS_PRICE_ENABLED` / `_DESC` |
| 底价 | `TRADE_SETTINGS_BASE_PRICE` / `_DESC` |
| 每次增加 | `TRADE_SETTINGS_PRICE_STEP` / `_DESC` |
| 无限次交易 | `TRADE_SETTINGS_INFINITE` / `_DESC` |
| 主机权威提示 | `TRADE_SETTINGS_HOST_ONLY` |
| 校验错误 | `TRADE_SETTINGS_INVALID_MULTIPLE` / `TRADE_SETTINGS_VALUE_TOO_LARGE` |

## 占位符

| 占位符 | 含义 | 示例 |
|---|---|---|
| `{PlayerName}` | 对方玩家名 | `{PlayerName} 想和你交换遗物。` |
| `{Price}` | 本次总价 | `共 {Price} 金币` |
| `{Share}` | 每人支付 | `每人 {Share}` |
| `{Seconds}` | 倒计时秒数 | `{Seconds} 秒后自动拒绝` |

- 占位符名称**不要翻译**；
- 当前按 `{Price}` 形式写；如果底层使用 SmartFormat 且需要转义，统一改成 `{{Price}}`，key 不变；
- 不要在文案里写死具体金币数/玩家名，全部用占位符。

## 加新语言

1. 在 `RelicTrade-strings.txt` 的每条下面加一行，例如：
   ```text
   <TRADE_ACCEPT>
   [ZH]接受
   [EN]Accept
   [JA]受け入れる
   ```
2. 在 `build_strings.py` 的 `add()` 数据里加 `ja` 字段，或直接维护一份 `ja.json`；
3. 如果游戏加载器要求按表拆分，生成 `tables/*.ja.json`；
4. 确认占位符原样保留。

## 接入约定

- **运行时不把文字烘焙进图片**：`option_relic_trade.png`、`button_confirm.png`、`panel_trade_9patch.png` 等素材本身都不含文字；按钮文字、标题、价格、状态全部由 key 填充。
- `docs/art/` 里的 mockup 文字只是设计预览，不是运行时素材。
- 原版 `RestSiteOption` 的标题/描述必须放在 `rest_site_ui` 表；否则游戏找不到 `OPTION_RELIC_TRADE.name`。
- 交易窗口/邀请/队友列表用 `trade_ui` 表；设置页用 `settings_ui` 表。
- 中文文案使用全角标点；英文使用 sentence case，按钮用 title case，短标签不加句号。
- 文本槽位/字号/换行预算见 [../art/layout-spec.md](../art/layout-spec.md)；英文按 1.3–1.8 倍宽度预留，状态行/邀请正文/设置说明允许两行。

## 校对注意

- 英文里 `Teammate's Relics`、`Their Offer` 这类短标签保持简洁；
- 状态文案不要带变量以外的标点歧义；
- 错误文案要能单独显示，不依赖上下文；
- 如果同一句在窗口和 Toast 里都出现，优先复用同一个 key，避免两处不一致。
