# 本地化（文案表）

## 结构

```text
localization/
├─ zhs/team_revive_ui.json   # 简体中文（默认）
└─ eng/team_revive_ui.json   # English
```

游戏按 `res://localization/<语言代码>/<表名>.json` 加载；**表名统一 `team_revive_ui`**，
不要新建 `settings_ui.json` / `rest_site_ui.json` 这类与原版同名的表（会覆盖原版）。

## 已用到的键

| 键 | 用途 |
|---|---|
| `SETTINGS_SECTION` | 设置页分组名 |
| `SETTINGS_ENABLED` / `_DESC` | 总开关 |
| `SETTINGS_LOWER_BOUND` / `_DESC` | 复活条下限开关 |
| `SETTINGS_DECAY` / `_DESC` | 每回合衰减百分比 |
| `POWER_DOWNED.title` / `.description` | 「濒死」buff（倒地态） |
| `POWER_REVIVED.title` / `.description` | 「复活」计数 buff（`{Amount}` = 次数） |
| `POWER_EXTRA_TURN.title` / `.description` | 隐藏的复活额外回合 Power（`IsVisible=false`，正常不显示） |

## 新增一种语言

1. 复制 `eng/team_revive_ui.json` 为 `<语言代码>/team_revive_ui.json`（代码见游戏 `localization/` 目录，如 `jpn`、`kor`、`fra`…）。
2. 只翻译值，不改键名；`{Amount}` 这类占位符保持原样。
3. **改完必须重新导出 pck**（只换 DLL 不会更新文案）：
   `godot --headless --path src/TeamRevive --export-pack BasicExport ...`
4. 进游戏切到该语言，检查 buff 名称/描述和设置页是否都显示正常（未翻译的键会显示原始 key）。

## 注意

- 文案里的 `{Amount}` 是 SmartFormat 占位符，翻译时不要拆开或改成全角。
- 缓存在 pck 里，测试前确认部署的是最新 pck（`Mods\TeamRevive\TeamRevive.pck`）。
- 新增语言不需要改代码；`POWER_*` 的 Title/Description 都从这张表取。
