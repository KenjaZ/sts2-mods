> **注意**：这里是设计稿/尺寸参考，部分文本槽位（状态行、Toast、队友状态、设置页说明）尚未全部实现。实际 UI/资源调用以 `../development/ui-and-assets.md` 和 `TradeUi.cs` 为准。

# Relic Trade · 美术资产 v0.2

这一版把所有 UI 文字都从图片里拿掉了：

- 运行时素材（图标/面板/按钮/遗物格/分隔线）**不含任何文字**；
- 布局稿也**不含文字**，只用金/棕色条表示文字槽位；
- 遗物图标**不再单独出图**，运行时直接使用游戏内 `RelicModel` 的原版图标。

![组件总览](component_sheet.png)

## 布局稿

| 预览 | 文件 | 用途 |
|---|---|---|
| ![交易窗口](trade_window_layout.png) | `trade_window_layout.png` | 交易窗口布局：左右遗物、中间选择、底部价格/状态/按钮 |
| ![邀请弹窗](invite_popup_layout.png) | `invite_popup_layout.png` | 邀请弹窗布局：标题/正文/价格/倒计时/按钮 |
| ![休息处](rest_site_layout.png) | `rest_site_layout.png` | 休息处四选项布局：图标 + 文字槽位 |

> 布局稿里的条块是**文字占位**，不是文案。具体字号、最大宽度、换行规则见 [layout-spec.md](layout-spec.md)。

## 运行时素材

| 文件 | 尺寸 | 说明 |
|---|---|---|
| `option_relic_trade.png` | 256×256 | 休息处“交换”图标，透明背景，可缩放到 64/96/128 |
| `icon_swap.png` | 256×256 | 交换/循环箭头，透明背景 |
| `slot_relic.png` | 160×160 | 遗物格，深色底 |
| `slot_relic_selected.png` | 160×160 | 遗物格选中态，金色高亮 |
| `panel_trade_9patch.png` | 512×512 | 交易窗口面板，9-patch |
| `button_confirm.png` | 320×88 | 确认/接受按钮底图，**无字** |
| `button_cancel.png` | 320×88 | 取消/拒绝按钮底图，**无字** |
| `divider.png` | 640×64 | 金铜色分隔线 |

## 检查清单

- [x] 休息处选项图标无文字，64px 下仍可辨认。
- [x] 按钮/面板/遗物格无文字，文字由 `Label` / `RichTextLabel` 填充。
- [x] 布局稿无文字，只用占位条标出文本区域。
- [x] 遗物格是空槽，实际使用游戏内 `RelicModel` 图标。
- [x] 中英文文本槽位按 1.3–1.8 倍宽度预留，状态行/邀请正文/设置说明允许两行。
- [x] 不再提供 `relic_icons.png` 占位遗物图标。
- [x] 不再提供带文字的 mockup 图片。

## 文本配套

- 文案总表：[../localization/RelicTrade-strings.txt](../localization/RelicTrade-strings.txt)
- 使用分级：[../localization/usage.md](../localization/usage.md)
- 布局/字号/换行：[layout-spec.md](layout-spec.md)

关键约定：

- `option_relic_trade.png` 等运行时 PNG 本身不含文字；
- 按钮文字不换行，超长用省略号；
- 状态行/邀请正文/设置说明用 `WordSmart` 自动换行，最多 2 行；
- 玩家名超过 18–20 字符截断并加 `…`；
- 遗物不可交易时只置灰，不画额外“不可用”角标，也不逐件弹窗。

## 接入路径

```text
res://images/ui/rest_site/option_relic_trade.png
res://images/ui/trade/icon_swap.png
res://images/ui/trade/slot_relic.png
res://images/ui/trade/slot_relic_selected.png
res://images/ui/trade/panel_trade_9patch.png
res://images/ui/trade/button_confirm.png
res://images/ui/trade/button_cancel.png
res://images/ui/trade/divider.png
```

- `panel_trade_9patch.png` 建议 9-patch margin `48`；
- `button_*` 可做 9-patch，margin `24`；
- 遗物图标不打包，直接读游戏 `RelicModel` 的原版图标。

## 风格

- 深胡桃木/炭黑底：`#14110D` ~ `#221A12`
- 旧铜边框：`#6E4A2E` / `#9C6F3E`
- 金色高光：`#CEA25C` / `#F1D191`
- 余烬橙：`#C65932`
- 暗红：`#7A2C26`
- 羊皮纸文字：`#E7D8B6`
- 青绿宝石：`#488F85`
- 金属灰：`#96A0A3`

## 生成脚本

- `generate_art.py`：只生成运行时无字素材（图标/面板/按钮/遗物格/分隔线）。
- `generate_layouts.py`：生成无字布局稿和组件总览。
- `measure_text.py`：用参考字体测量关键中英文文案宽度，配合 `layout-spec.md` 检查槽位。

这些仍是占位/概念资产，后续可以替换成正式手绘；但“无字 + 游戏内遗物图标”的接入方式不变。
