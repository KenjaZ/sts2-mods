# 美术与资源

> 美术由外部美术 AI 产出，**逐张规格见 [../art/asset-generation-brief.md](../art/asset-generation-brief.md)**。
> 本文只负责：清单、路径、尺寸依据、集成与占位方案。
> 每张图实际使用的生成提示词记录在 [../art/prompts.md](../art/prompts.md) 对应条目下。

最后更新：2026-12-18

---

## 1. 资源清单（共 18 个：17 必需 + 1 可选）

> 当前进度（2026-12-15）：17/18 已定稿（房间背景、地图节点本体/描边、历史头像本体/描边、两张卡面、附魔图标、9 张遗物图标；遗物图标另各配 `_outline.png`，**2026-12-15 晚由白改纯黑**（游戏内小图标的轮廓层显示为黑边，白版备份 `docs/art/backups/20261215_outline_white/`））；另加 **寄生脐带 +1 / +2 升级图 2 张**（2026-12-15 晚，+2 及以上复用 +2 图；3 张寄生脐带卡面均于 2026-12-18 换为画风优化版）；可选 Mod 封面未导入游戏内 `images/mod_image.png`；工坊主图与 `docs/art/promo/` 封面/海报已更新。

| # | 资源 | 数量 | 原版路径约定 | 依据尺寸 |
|---|---|---|---|---|
| 1–2 | 先古地图节点图标（本体 + 描边） | 2 | `ancientmap/<名>.png` + `_outline.png` | **278×278**（实测） |
| 3–4 | 先古历史记录图标（本体 + 描边） | 2 | `runhistory/<名>.png` + `_outline.png` | **88×88**（实测） |
| 5–13 | 遗物图标 | 9 | `relics/<relic_id>.png` | **256×256**（实测） |
| 14–15 | 卡面插画 | 2（+ 寄生脐带升级图 2） | `cards/<card_id>.png`；升级图 `umbilical_parasite_1.png` / `_2.png` | 普通/状态卡 **512×389**（横版）；先古卡 **512×720**（竖版）；升级图同 512×389 |
| 16 | 附魔图标 | 1 | `enchantments/<enchant_id>.png` | 256×256（建议） |
| 17 | 先古房间背景 | 1 | `ancientbg/<名>.png` | 原版 1024×576；本 Mod 当前用 **2048×1152**（2K，整张全屏显示），建议上限 2560×1440 |
| 18 | Mod 封面（可选） | 1 | `mod_image.png` | 512×512（建议） |

**参照物（原版）**：`src\WikiIndex\cache\assets\v0.115.0\` 下有 `ancientmap\`、`runhistory\`、`ancientbg\`、`relics\`、`cards\` 等目录，可直接量规格与视觉密度。

### 必须遵守的画法限制（美术侧）

- **地图节点本体：纯黑卡通风格**（`#000000`，透明底）；描边版纯白轮廓，与本体严格对位。
- **历史记录图标：极简粗线条卡通头像**（透明底，与地图节点同一形象）。
- 卡面不画卡框/费用/文字；**寄生脐带（2026-12-15 由「脐带寄生」改名）=普通状态卡，512×389 横版；死光=先古卡模板（`CardRarity.Ancient`），512×720 竖版**；寄生脐带升级图同样 512×389（0 级原图 / +1 / +2 及以上复用 +2）；房间背景满幅不透明 16:9。
- 全套无文字、水印、边框。其余由美术自行决定。

---

## 2. 本项目文件放哪

```text
src/AncientEventMod1_DevouringVoid/images/
├─ packed/map/ancients/   ancient_node_devouring_void.png / _outline.png
├─ ui/run_history/        devouring_void.png / _outline.png
├─ relics/                devouring_tentacle.png 等 9 张
├─ cards/                 umbilical_parasite.png、umbilical_parasite_1.png、umbilical_parasite_2.png、death_ray.png
├─ enchantments/          devour.png
└─ bg_devouring_void.png  房间背景（当前 2048×1152；挂到背景场景）
```

- 这些图在 `res://` 下，会打进 `DevouringVoid.pck`。
- 代码用 RitsuLib 的资源覆盖接口指向它们（`AncientPresentationAssetProfile`、`ModEventTemplate` 的背景场景等），**不改原版图集**。
- 每张 PNG 旁的 `*.png.import` 是 Godot 导入元数据，**必须保留**。
- **房间背景**：原版先古背景是 `scenes/events/background_scenes/<id>.tscn` 场景；
  我们的 PNG 由一个最小 `.tscn`（根 Control + 深色 ColorRect 垫底 + 取"可见区域"的 TextureRect）承载，
  通过 `EventAssetProfile` 的背景场景路径挂上；16:9 下整张图可见，其他宽高比由深色底补边。

---

## 3. 尺寸依据

| 资源 | 尺寸 | 来源 |
|---|---|---|
| 地图节点 | 278×278 | `ancientmap\` 16 张全部如此 |
| 历史图标 | 88×88 | `runhistory\` 16 张全部如此 |
| 房间背景 | 1024×576 | `ancientbg\` 8 个先古各一张（另有 2 张 1024×480 变体，不采用） |
| 遗物 | 256×256 | `relics\` 316 张全部如此 |
| 卡面 · 普通/状态卡 | 512×389 | `cards\` 718 张中 687 张如此；寄生脐带用此规格（横版） |
| 卡面 · 先古卡 | 512×720 | `cards\` 中 21 张 `rarity=ancient` 的卡全部为竖版（20 张 512×720、1 张 512×717，取整 512×720）；死光用此规格（竖版） |
| 附魔 | 256×256 | 索引里**没有**附魔图，按遗物图同规格给 |

> 附魔图标若实测原版尺寸不同，只需改规格，不改代码（加载走资源覆盖接口）。
> 生图时该选什么画面比例（1:1 / 4:3 / 16:9）见 [../art/asset-generation-brief.md](../art/asset-generation-brief.md) §2.1。

---

## 4. 占位方案

- 先用脚本生成纯色块 + 文件名文字的占位图（尺寸按 §1），保证流程可跑。
- 占位脚本放 `docs/art/`（已 `.gdignore`，不进 pck）。
- 正式图同名覆盖即可，无需改代码。

---

## 5. 待确认（集成期）

1. Mod 封面：`docs/art/promo/cover_devouring_void_1024.png` 与工坊主图 `src\ModUpload\DevouringVoid\image.png` 已更新为「虚空噬灭 / VOID DEVOURER」；游戏内 `images/mod_image.png` 仍未导入，`project.godot` 的 `config/icon` 也**未设置**。
2. 房间背景的 `.tscn` 包装方式（实现时定，可能用 `EventBackgroundScenePatch` 的 `CustomBackgroundScenePath`）。
3. 先古的 `epithet`（副称号）文案。

---

## 6. 第二阶段新增资源（2026-12-18 已全部接入）

| 资源 | 数量 | 建议路径 | 规格/备注 |
|---|---|---|---|
| 事件背景 · 癫狂教徒 | 1 | `images/bg_mad_cultist.png`（`InitialPortraitPath`） | **已裁切 2K 16:9（2048×1152）**；实测默认事件布局全屏；源图 2:1 备份在 `docs/art/backups/20261218_bg_mad_cultist/` |
| 事件背景 · 考古遗迹 | 1 | `images/bg_archaeological_ruins.png` | **已裁切 2K 16:9（2048×1152）**；与高塔风格不同；源图 2:1（2688×1344）备份在 `docs/art/backups/20261218_bg_archaeological_ruins/` |
| 卡面 · 幻象 / Illusion | 1 | `images/cards/illusion.png` | 诅咒牌，普通卡规格 512×389；已定稿（2026-12-18，用户提供 GPT 图「幻象4」裁切） |
| 卡面 · 未知烙印 / Unknown Brand | 1 | `images/cards/unknown_brand.png` | 任务牌，512×389；已定稿（2026-12-18，用户提供 GPT 图裁切） |
| 卡面 · 吞噬烙印 / Devouring Brand | 1 | `images/cards/devouring_brand.png` | 能力/事件牌，512×389；已定稿（2026-12-18，用户提供 GPT 图裁切） |
| 能力图标 · 吞噬烙印 | 1 | `images/powers/devouring_brand_power.png` | 用户提供的 1024×1024 白底红旋涡，去白底转透明并缩放到 256×256；`DevouringBrandPower` 的 `PowerAssetProfile` 使用 |
| 遗物图标 · 诅咒雕像 | 1 | `images/relics/cursed_artifact.png` + `_outline.png` | 256×256；已定稿（2026-12-18，用户提供 GPT 图「诅咒雕像3」去白底 + 纯黑轮廓） |

- 第二阶段 7 个文件均已定稿并接入；Act1/Act2 背景、三张卡面、诅咒雕像图标与描边、能力图标均已随 22:06 构建导入并导出 PCK。
- 第二阶段不新增先古，因此不需要地图节点/历史头像/先古背景。
- 硬规格与自查见 [../art/asset-generation-brief.md](../art/asset-generation-brief.md) §8；提示词记录见 [../art/prompts.md](../art/prompts.md) §7。
