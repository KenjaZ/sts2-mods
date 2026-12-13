# UI 与美术资源 / UI & Assets

## 1. UI 入口

所有 UI 由 [TradeUi.cs](../../RelicTradeCode/UI/TradeUi.cs) 纯代码构建，没有 `.tscn`。

| 方法 | 页面 | 尺寸（panel） | 说明 |
|---|---|---:|---|
| `ShowPicker(Player owner, Action<Player> onPick, Action onCancel)` | 队友选择 | 680×560 | 2 列 × 4 行 = 8 格；所有队友显示，不可交换置灰 |
| `ShowInvite(ulong from, int price, int share, Action<bool> onResponse)` | 接受/拒绝 | 680×400 | 标题/正文垂直居中，按钮底部 |
| `ShowWindow()` | 交易主窗 | 1120×760 | 左右遗物图标格 + 中间循环箭头价格 |
| `UpdateWindow()` | 交易主窗 | 同上 | 复用根节点重建内容 |
| `CloseAll()` | 所有 | — | 隐藏 + QueueFree |

### Picker 布局

- `ScrollContainer` 视口 `620×360`（横向禁用、纵向自动），内层 `Control` 高度 = `rows × 90`。
- `rows = max(4, ceil(队友数 / 2))`：4 行 = 8 格是“一屏”，超过 4 行才出现滚动条。
- `cellHeight=90`，两列 `cellWidth=310`。
- 空槽背景数量 = `rows × 2`；横线 `rows-1` 条 + 一条竖线。
- 三条横线 + 一条竖线，线色 `(0.62,0.52,0.36,0.36)`，形成“丰”字。
- 每个队友：
  - `reasonLabel` 在卡片上方（`y+3`，高 17），显示不可交换原因；
  - 卡片 `y+21`，高 60，头像 42，名字 19；
  - 不可交换：`Disabled=true` + `Modulate=(0.55,0.55,0.55,1)`。
- 原因优先级：`Busy` → `NoAction` → `NoRelic` → `NoGold`。

### Invite 布局

- 顶部 `ExpandFill` spacer，标题/正文/价格居中。
- 底部 `ExpandFill` spacer，拒绝/接受按钮在底部。
- 按钮 `HBoxContainer.Alignment=Center`。
- 文案使用 `TRADE_INVITE_BODY` 的 `{PlayerName}`，昵称来自游戏平台接口。

### Window 布局

- 左：队友遗物图标格；
- 中：`我的选择` + 已确认金边/逆光 + 循环箭头 + `对方选择`；
- 右：我的遗物图标格；
- 下方：状态、提示、取消/确认。

遗物格：

- `GridContainer.Columns=4`；
- 每格 `82×82`，图标 `icon_max_width=58`，居中；
- 只显示图标，不显示名字/稀有度；
- 边框颜色按 `RelicRarity`；
- 选中：边框加粗 + 金色。
- 排序：`Starter → Ancient → Event → Shop → Rare → Uncommon → Common`。

### 已确认高亮

`MakeRelicSlot(relic, frameTexture, confirmed)`：

- 未确认：普通 `slot_relic.png`；
- 确认：`slot_relic_selected.png` + `StyleBoxFlat` 金边 + `ShadowColor` 金色半透明 + `ShadowSize=14`；
- 通过 `session.MyConfirmed / OtherConfirmed` 传入。

### 中间循环箭头

`MakeSwapArrow(LocalTradeSession session)`：

- 背景：`icon_swap.png`；
- 中间：金色粗体 `TradeManager.CurrentPrice`（活价，保证显示等于实际扣款）；
- 字号 32，描边 5；
- 通过 `TRADE_PRICE_FORMAT` 生成 tooltip（总价/每人），价格为 0 时用 `TRADE_PRICE_FORMAT_FREE`。

### 顶部栏指示器

`TopBarStatus` 用 RitsuLib 的 `ModTopBarButtonRegistry.RegisterOwned("trade_price", ...)` 注册原生顶部栏按钮：

- 图标复用 `res://images/ui/trade/icon_swap.png`（与交易窗中间箭头同一张图，不新出美术）；
- 数字 = `TradeManager.CurrentPrice`（总价），走 `CountProvider`，原版数字弹起动画；
- `VisibleWhen` 只在联机 run（`Players.Count > 1`）返回 true，单人隐藏；
- 纯展示，`OnClick` 是空实现（RitsuLib 要求非空）；
- 悬停提示不读原版 `static_hover_tips`（不能被 mod 覆盖），由 `TopBarTipPatch` 换成 `trade_ui` 的 `TRADE_TOPBAR_DESC`。

## 2. 运行时 PNG

物理路径：

```text
src/RelicTrade/images/ui/rest_site/
src/RelicTrade/images/ui/trade/
```

Godot 资源路径：

```text
res://images/ui/rest_site/option_relic_trade.png
res://images/ui/trade/panel_trade_9patch.png
res://images/ui/trade/button_confirm.png
res://images/ui/trade/button_cancel.png
res://images/ui/trade/slot_relic.png
res://images/ui/trade/slot_relic_selected.png
res://images/ui/trade/icon_swap.png
res://images/ui/trade/divider.png
```

| 文件 | 尺寸 | 用途 | 备注 |
|---|---:|---|---|
| `option_relic_trade.png` | 256×256 | 休息处“交换”图标 | 透明背景，无文字 |
| `panel_trade_9patch.png` | 512×512 | 面板 | 9-patch margin 48 |
| `button_confirm.png` | 320×88 | 确认/接受底图 | 无文字；StyleBoxTexture margin 24 |
| `button_cancel.png` | 320×88 | 取消/拒绝底图 | 无文字 |
| `slot_relic.png` | 160×160 | 遗物框 | 无字 |
| `slot_relic_selected.png` | 160×160 | 选中/确认框 | 金边 |
| `icon_swap.png` | 256×256 | 循环箭头 | 中间留空给价格 |
| `divider.png` | 640×64 | 分隔线 | 备用 |

加载入口：

```csharp
GD.Load<Texture2D>($"res://images/ui/trade/{name}")
```

### 加新 PNG

1. 放到 `images/ui/trade/`（或 rest_site）。
2. 用 Godot 导入（生成 `.import`）。
3. 若需要加载，在 `TradeUi.LoadTexture` 的目录约定内命名，或新增明确路径常量。
4. 重新导出 pck；仅部署 DLL 不会带新图片。
5. 更新本文件和 [docs/art/README.md](../art/README.md)。

## 3. 颜色

稀有度来自游戏 `StsColors`：

| Rarity | 颜色 | 用途 |
|---|---|---|
| Starter | `StsColors.red` | 边框 |
| Common | `StsColors.lightGray` | 边框 |
| Uncommon | `StsColors.blue` | 边框 |
| Rare | `StsColors.gold` | 边框 |
| Shop | `StsColors.green` | 边框 |
| Event | `StsColors.purple` | 边框 |
| Ancient | `StsColors.orange` | 边框 |
| None | `StsColors.gray` | 兜底 |

已确认框的逆光：金色 `StsColors.gold` 半透明 shadow；不是把稀有度色改掉。

背景/文字参考：

```text
背景         #14110D ~ #221A12
旧铜边框     #6E4A2E / #9C6F3E
金色高光     #CEA25C / #F1D191
余烬橙       #C65932
暗红         #7A2C26
羊皮纸文字   #E7D8B6
青绿宝石     #488F85
金属灰       #96A0A3
```

## 4. UI 生命周期规范

- 只创建一个 `_root`，`Build` 复用它。
- 清内容用：

```csharp
_root.RemoveChild(child);
child.QueueFree();
```

不要在按钮 `Pressed` 信号里 `Free()` 父节点/根节点，会触发：

```text
Object '<...>' was freed or unreferenced while a signal is being emitted from it
```

- `CloseAll` 先 `Hide()` 再 `QueueFree()`。
- `ShowWindow`/`UpdateWindow` 可以全量重建；后续要保留滚动位置时改成增量更新。
- `EnsureRoot` 取 `NRun.Instance.GlobalUi`；没有 GlobalUi 时直接放弃（例如非 run 场景）。

## 5. 设计稿与生成脚本

设计资产：

```text
docs/art/component_sheet.png
docs/art/trade_window_layout.png
docs/art/invite_popup_layout.png
docs/art/rest_site_layout.png
docs/art/ui_preview_trade_v2.png
docs/art/ui_preview_picker_v2.png
docs/art/ui_preview_invite_v2.png
```

生成脚本：

```text
docs/art/generate_art.py
docs/art/generate_layouts.py
docs/art/measure_text.py
docs/art/generate_ui_preview_v2.py
docs/art/generate_ui_preview_v3.py
```

注意：
- 这些是**设计/占位稿**，运行时不加载 `docs/`。
- `generate_ui_preview_v3.py` 里引用了截图附件路径，换机器需要改 `SHOT`。
- 运行时空 PNG 在 `images/`，不要从 `docs/art/` 直接加载。

## 6. 文本和本地化

- 唯一表：`localization/zhs/trade_ui.json`、`localization/eng/trade_ui.json`。
- 所有 UI 文案走 `TradeUi.L(key)`。
- 休息处标题走 `IModRestSiteOptionCustomTitle`。
- 配置项文案走 JmcModLib 的 `DisplayNameKey`/`DescriptionKey`，也在 `trade_ui`。
- **禁止**同名 `settings_ui.json` / `rest_site_ui.json`。

文案审计：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\verify-localization.ps1
```

详见 [../localization/usage.md](../localization/usage.md)。
