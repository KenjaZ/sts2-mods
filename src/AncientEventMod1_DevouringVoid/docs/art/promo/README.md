# 虚空噬灭宣传图（2026-12-18 刷新）

> 状态：宣传图与封面为预览/发布用素材；不写入 `images/mod_image.png`，不改 `project.godot`，也不重导 PCK。
> 2026-12-18：旧 A 海报与两张封面备份在 `docs/art/backups/20261218_promo_refresh/`。

## 名称口径

- **MOD 名**：`虚空噬灭 / Void Devourer`
- **先古之民**：`噬灭虚空 / Devouring Void`
- 海报大标题用 MOD 名「虚空噬灭 / VOID DEVOURER」；其下单独标注「先古之民 · 噬灭虚空 / ANCIENT: DEVOURING VOID」。

## 三版海报

| 文件 | 设计 |
|---|---|
| `poster_design_a_starfall_3200x1800.png` | **A 星蚀**：沿用暖粉橙背景与中心大标题；左侧 5 张新卡（死光、噬灭附魔·凌虐、寄生脐带 0/+1/+2），右侧 3×3 遗物玻璃面板；整体最接近既有版式。 |
| `poster_design_b_archive_3200x1800.png` | **B 典籍**：冷青/靛蓝调，标题左置；5 张卡横排在上，下方 3×3 遗物档案（图标 + 双语条目），信息密度高、更像设定集。 |
| `poster_design_c_ritual_3200x1800.png` | **C 仪式**：居中标题 + 中间五张卡，下方整幅暗红遗物带；更有海报/仪式感，标题和眼睛背景对比更强。 |
| `poster_design_2_cult_and_ruins_3200x1800.png` | **海报 2（事件篇）**：左上是「癫狂教徒」「考古遗迹」两个事件场景，右侧是未知烙印、吞噬烙印、吞噬烙印+、幻象四张卡，下面是诅咒雕像；不放任何一期/二期字样。 |

快速预览：`preview_poster_design_a_starfall_1600.jpg`、`preview_poster_design_b_archive_1600.jpg`、`preview_poster_design_c_ritual_1600.jpg`。
3200×1800 原图在对应文件名。A 版已换用 `cards/20261218/` 的新卡面；海报 2 是独立的新设计，B/C 保留为备选。

## 画面元素来源

- **背景**：`images/bg_devouring_void.png`（2026-12-15 暖粉橙光「新 1」，2048×1152）。
- **游戏内卡面**：优先使用 `docs/art/promo/cards/20261218/`
  - `card_death_ray.png` / `card_death_ray_plus.png`：死光 / 死光+；
  - `card_mangle_devour_enchanted.png`：**原版卡「凌虐 / MANGLE」+ 噬灭附魔**（附魔示例仍是凌虐）；
  - `card_umbilical_parasite.png` / `card_umbilical_parasite_plus1.png` / `card_umbilical_parasite_plus2.png`：寄生脐带 0 / +1 / +2（新卡面）；
  - `card_unknown_brand.png` / `card_devouring_brand.png` / `card_devouring_brand_plus.png` / `card_illusion.png`：海报 2 的事件牌、能力牌与诅咒；
  - 旧版 `cards/` 素材仍保留为历史版本；B/C 仍使用旧素材。
- **地图节点**：`images/packed/map/ancients/ancient_node_devouring_void.png` + `_outline.png`。
- **遗物图标**：`images/relics/*.png` + 黑 `_outline.png`；海报按主题分行（触须 / 天体 / 影响）。
- **遗物文字**：直接读取 `DevouringVoid/localization/{zhs,eng}/relics.json` 的 description；`[gold]` `[blue]` `[purple]` 转为对应高亮色。已包含 2026-12-16 两批平衡改动（旧日胞衣 15+4 再生、异形构造体本场战斗、超引力核心击杀或击破格挡、盲目之种免疫等）。

## 重新生成

```powershell
python docs/art/promo/generate_promo.py
```

依赖 Pillow、numpy 与 Windows 系统字体（STZHONGS、Georgia、微软雅黑、Segoe UI、Bahnschrift）。

脚本输出 A/B/C 与海报 2、对应 `preview_*`，并重生成 `cover_devouring_void_1024.png` / `_512.png`（封面标题文本为「虚空噬灭 / VOID DEVOURER」）。
