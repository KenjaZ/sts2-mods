# 噬灭虚空宣传图 / 封面（预览）

> 状态：**仅预览，未导入 mod**。没有写 `images/mod_image.png`，没有改 `project.godot`，也没有重导 pck。

> **2026-12-16 注意**：宣传图/封面生成后，mod 又做了两批平衡改动（死光改技能牌、噬灭之触只附魔攻击/技能、盲目之种追加免疫脆弱/易伤、寄生脐带升级上限 +2；旧日胞衣 15 最大生命 + 4 再生、异形构造体 0 费持续本场战斗、超引力核心击杀或击破格挡触发）。当前 `promo_*` / `cover_*` 与 `cards/*` 仍是改动前的版本；重新出图前需要重截死光（类型牌匾改为「技能」）、脐带新文案等卡面并重跑 `generate_promo.py`（遗物描述会自动读最新 localization）。

## 成品

| 文件 | 规格 | 说明 |
|---|---|---|
| `promo_devouring_void_3200x1800.png` | 3200×1800（16:9） | 宣传大图；海报式拼贴，含 死光、寄生脐带 0/+1/+2、噬灭附魔的虚空形态、先古地图节点、3×3 遗物（中英效果 + 高亮） |
| `cover_devouring_void_1024.png` | 1024×1024 | 封面设计稿（高清） |
| `cover_devouring_void_512.png` | 512×512 | 最终 Mod 封面规格（由 1024 缩出） |
| `preview_promo_1600.jpg` | 1600×900 | 宣传图快速预览 |

## 画面元素来源

- **背景**：`images/bg_devouring_void.png`（2026-12-15 暖粉橙光「新 1」，2048×1152）。
- **游戏内卡面**：测试环境把窗口设为 2560×1440 后截图（UI 逻辑分辨率为 1920×1080）。
  - `死光`、`寄生脐带`（0 级）、`虚空形态 × 噬灭`：从 `NInspectCardScreen`（卡牌查看界面，1.75 倍大卡）截取，约 870×1160。
  - `寄生脐带 +1 / +2`：战斗中手牌悬停态（约 400×563）；已用 0 级卡面的轮廓做透明抠图，去掉战斗背景。
  - 原始截图在 `src\TestPilot\out\DevouringVoid\2026-12-16-promo\`（inspect_*、hover_parasitic_*）。
  - `cards/*.png` 是裁好的卡面；`cards/*_alpha.png` 是去掉截图背景后的透明版本（生成脚本：`prepare_card_alpha.py`）。
- **地图节点**：`images/packed/map/ancients/ancient_node_devouring_void.png`（白色线稿）+ `_outline.png`（黑底轮廓），叠加后使用。
- **遗物图标**：`images/relics/*.png` + 黑 `_outline.png`，按 3×3 排列；宣传大图按主题分行：
  1. 克苏鲁（触须）：噬灭之触 / 诡异脐带 / 旧日胞衣
  2. 天体：异形构造体 / 极聚化能量 / 超引力核心
  3. 影响：疑团碎屑 / 癫狂回响 / 盲目之种
- **遗物文字**：直接读取 `DevouringVoid/localization/{zhs,eng}/relics.json` 的 description；把 `[gold]` `[blue]` `[purple]` 转成金色/蓝色/紫色高亮并加粗，其余为正文色。全部 9 件中英文效果都完整保留。
- **附魔示例**：原版卡 `虚空形态 / VOID_FORM`（储君 Regent 卡）在游戏内用 `console enchant DEVOURING_VOID_ENCHANTMENT_DEVOUR` 附上噬灭；卡面保留紫色附魔图标、描述追加的「重放1。消耗。」。
- **文字/统计**：`9 RELICS · 2 CARDS · 1 ENCHANTMENT` 等；所有标题、卡名、遗物名与效果均为中英双语。

## 设计备忘

- 中文标题用 `STZHONGS.TTF`（华文中宋），英文标题用 `Georgia Bold`，中文正文 `Microsoft YaHei`，英文正文 `Segoe UI`，标签/数字 `Bahnschrift`。
- 背景压暗 + 下部轻微模糊；上方保留先古之眼/触手作为主视觉。
- 卡片为透明抠图 + 倾斜 + 阴影/光晕拼贴；遗物为 3 行 3 列深色玻璃质感面板。
- 遗物描述里的高亮来自本地化 BBCode，未改动原文。

## 重新生成

```powershell
# 如只改了卡面截图：先重新抠图
python docs/art/promo/prepare_card_alpha.py
# 生成全部成品
python docs/art/promo/generate_promo.py
```

依赖 Pillow、numpy，以及 Windows 系统字体（STZHONGS、Georgia、微软雅黑、Segoe UI、Bahnschrift）。

## 备注 / 可继续微调

- 目前封面不含卡牌，只保留先古之眼 + 标题 + 9 枚遗物图标 + 地图节点纹章；宣传大图承载完整信息。
- 卡面为游戏内真实渲染；`+1 / +2` 是手牌悬停截图，分辨率低于查看界面的大卡（但足够 310px 宽显示）。
- 地图节点本体在游戏资源里是白色线稿（黑 `_outline` 作底），所以宣传图上呈白色纹章状。
