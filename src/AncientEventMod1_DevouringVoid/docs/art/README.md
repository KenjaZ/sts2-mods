# 设计稿与美术记录

> 本目录被 `docs/.gdignore` 覆盖，**不会打进 pck**。

---

## 文件

| 文件 | 说明 |
|---|---|
| `design_sheet_devouring_void.png` | **策划图**：先古之民设定 + 9 件遗物 + 2 张卡 + 1 种附魔的一页纸总览 |
| `generate_design_sheet.py` | 生成上面那张图的脚本（Pillow，纯代码排版） |
| `asset-generation-brief.md` | **美术资源交付规格**：交给美术 AI 的 18 个文件硬规格（尺寸/透明/命名/自查，**不写内容指导**） |
| `prompts.md` | **提示词记录**：每个美术资源条目下记录最终采用的生成提示词与状态 |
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
- 已定稿资源直接放在项目 `images/` 下（例如地图节点本体/描边在 `images/packed/map/ancients/`），
  候选图与多轮记录已清理，不再保留。
