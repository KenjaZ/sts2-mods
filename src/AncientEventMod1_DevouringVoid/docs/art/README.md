# 设计稿与美术记录

> 本目录被 `docs/.gdignore` 覆盖，**不会打进 pck**。

---

## 文件

| 文件 | 说明 |
|---|---|
| `design_sheet_devouring_void.png` | **策划图**：先古之民设定 + 9 件遗物 + 2 张卡 + 1 种附魔的一页纸总览 |
| `generate_design_sheet.py` | 生成上面那张图的脚本（Pillow，纯代码排版） |
| `asset-generation-brief.md` | **美术资源交付规格**：第一阶段 18 个文件 + 第二阶段 7 个待交付文件的硬规格（尺寸/透明/命名/自查，**不写内容指导**） |
| `prompts.md` | **提示词记录**：第一阶段与第二阶段条目的提示词/状态 |
| `backups/` | 被替换的旧版成品图备份（本地保留，不参与构建） |

---

## 重新生成

```powershell
python docs/art/generate_design_sheet.py
```

- 字体从系统字体目录解析（`%WINDIR%\Fonts` 下的 `msyh.ttc` / `msyhbd.ttc` / `simhei.ttf`），脚本里不写死用户名路径。
- 改文案直接改脚本里的 `GROUPS` / `COMPANIONS` 数据块，然后重跑即可；版式会按文字量自动调整高度。
- 输出为 1600px 宽的竖版 PNG。

---

## 用途

- 策划图是**给人和会话看的规格总览**，不参与构建，也不进发布包。
- 正式美术资源的清单与路径见 [../development/ui-and-assets.md](../development/ui-and-assets.md)。
- **第二阶段（2026-12-18）**：2 张普通事件背景 + 3 张卡面 + 诅咒雕像图标与描边 + 1 张用户提供的吞噬烙印能力图标已全部定稿并接入；硬规格见 `asset-generation-brief.md` §8，状态见 `prompts.md` §7。工坊封面、A 海报、事件篇海报与预览已单独整理在 `promo/`，不写入游戏内 `images/mod_image.png`。
- 已定稿资源直接放在项目 `images/` 下（例如地图节点本体/描边在 `images/packed/map/ancients/`），
  候选图与多轮记录已清理，不再保留。
