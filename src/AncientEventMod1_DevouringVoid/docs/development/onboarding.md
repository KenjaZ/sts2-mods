# 开发者入门 / New Session Onboarding

> 给接手的开发者或新的 AI 会话：先读这一页，再读 [architecture.md](architecture.md) 和 [lessons.md](lessons.md)。
> 玩法规格在 [../gameplay/current-design.md](../gameplay/current-design.md)。

最后更新：2026-12-14

---

## 1. 你在哪

> **占位符约定**：本文档不写入任何本机绝对路径。
> `<WORKSPACE>` = 工作区根目录，`<STS2>` = 游戏安装目录。
> 实际值写在 `local.props`（已 gitignore）里，不要抄进任何入库文件。

| 项 | 路径 |
|---|---|
| 工作区 | `<WORKSPACE>` |
| 本项目 | `<WORKSPACE>\src\AncientEventMod1_DevouringVoid` |
| 游戏 | `<STS2>` |
| 本地 Mod 目录 | `<STS2>\Mods\DevouringVoid\` |
| 工坊目录 | `<Steam 库>\steamapps\workshop\content\2868840\` |

- ModId：`DevouringVoid`（工程名/程序集名，**ASCII**）
- 项目目录带英文前缀 `AncientEventMod1_`，方便后续先古事件系列排列
- 目标游戏版本：**0.115.0**（`release_info.json` 实测）
- 前置：**RitsuLib 0.6.18**（工坊 `3747602295`）；**不依赖 JmcModLib**

---

## 2. 环境清单

| 项 | 值/路径 |
|---|---|
| .NET SDK | 9.0.305，`tools\dotnet\dotnet.exe` |
| Godot | **4.5.1 stable Mono**，`tools\godot\Godot_v4.5.1-stable_mono_win64\...exe` |
| ilspycmd | `tools\ilspy\ilspycmd.exe` |
| 反编译源码 | `tools\decompiled`（`sts2_full` / `ritsulib2`） |
| 游戏程序集 | `<STS2>\data_sts2_windows_x86_64\sts2.dll` |
| 游戏 API XML | `<STS2>\data_sts2_windows_x86_64\sts2.xml` |
| 游戏日志 | `%APPDATA%\SlayTheSpire2\logs\godot.log` |

### 2.1 本机路径不写死

- `local.props`（**已 gitignore**）放 `Sts2Path` 与 `GodotPath`；`csproj` 与 `Directory.Build.props` 不出现本机绝对路径。
- 新机器：复制 `local.props` 模板，改两个路径即可。

---

## 3. 构建

> 构建前先确认**游戏已关闭**。

### 3.1 只编 DLL（迭代开发）

```powershell
$root = '<WORKSPACE>'      # 换成实际工作区根目录
$env:DOTNET_CLI_HOME = "$root\tools\dotnet-home"
$env:NUGET_PACKAGES  = "$root\tools\nuget-packages"
$env:TEMP = "$root\tools\temp"; $env:TMP = "$root\tools\temp"

& "$root\tools\dotnet\dotnet.exe" build "$root\src\AncientEventMod1_DevouringVoid\DevouringVoid.csproj" `
  -c Debug --no-restore -m:1 -p:UseSharedCompilation=false `
  -p:CopyModOnBuild=false -p:RunPckExport=false /nodeReuse:false
```

### 3.2 完整构建（DLL + 复制到游戏 + 导出 pck）

需要 `local.props` 里 `GodotPath` 有效：

```powershell
& "$root\tools\dotnet\dotnet.exe" build "$root\src\AncientEventMod1_DevouringVoid\DevouringVoid.csproj" `
  -c Debug -m:1 -p:UseSharedCompilation=false /nodeReuse:false
```

- 产物：`<STS2>\Mods\DevouringVoid\{DevouringVoid.dll, DevouringVoid.json, DevouringVoid.pck}`
- **改了 PNG / 本地化就必须重新导出 pck**，只复制 DLL 不够。
- 若 Godot 直接写游戏目录失败，先导出到 `tools\temp` 再复制。

### 3.3 Godot 环境变量

```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
$env:DOTNET_ROOT = '<WORKSPACE>\tools\dotnet'
```

---

## 4. 开始写代码前必须知道

1. `DevouringVoidCode/` 目前**为空**，`Entry.cs` 尚未创建，构建只会得到空程序集，这是当前合法状态。
2. 第一个要创建的类是 `DevouringVoidCode/Entry.cs`（初始化 + `ModContentPackBuilder` 注册）。
3. 注册顺序：先 `Enchantment` / `Card` / `Relic`，再 `ActAncient`。
4. 所有随机走 `RunState.Rng.*`，禁止 `System.Random`。
5. 本地化四张表：`ancients` / `relics` / `cards` / `enchantments`，中英双语，术语先查 [../localization/glossary.md](../localization/glossary.md)。

---

## 5. 调试手段

| 目的 | 手段 |
|---|---|
| 直接进这个先古事件 | 开发控制台 `ancient DEVOURING_VOID` |
| 强制某个选项 | `ancient DEVOURING_VOID <选项名片段>` |
| 查看可用选项 | RitsuLib 调试面板（Ancients 分类） |
| 加遗物 / 加附魔 / 改费 | RitsuLib 调试面板 |
| 读取游戏内状态、截图 | TestPilot（`src\TestPilot\`） |

---

## 6. API 参考优先级

1. **RitsuLib API XML**：`<STS2>\Mods\STS2-RitsuLib\compat\0.115.0\STS2-RitsuLib.Runtime.xml`
2. **反编译 C#**：`tools\decompiled\sts2_full`、`tools\decompiled\ritsulib2`
3. **游戏 API XML**：`<STS2>\data_sts2_windows_x86_64\sts2.xml`
4. **单类型反编译**：

```powershell
$root='<WORKSPACE>'
$env:DOTNET_ROOT="$root\tools\dotnet"
$env:DOTNET_ROLL_FORWARD='Major'
& "$root\tools\ilspy\ilspycmd.exe" -t 'MegaCrit.Sts2.Core.Models.AncientEventModel' `
  '<STS2>\data_sts2_windows_x86_64\sts2.dll'
```

5. **中文术语**：先查工作区 `wiki_lookup` 工具，不要猜 ID。

---

## 7. 文档索引

- [../gameplay/current-design.md](../gameplay/current-design.md) — 玩法规格（唯一来源）
- [architecture.md](architecture.md) — 实现映射与风险登记
- [ui-and-assets.md](ui-and-assets.md) — 美术资源清单与占位方案
- [lessons.md](lessons.md) — 已确认的引擎事实与踩坑
- [handoff.md](handoff.md) — 当前状态、未验证项、下一步
- [../localization/glossary.md](../localization/glossary.md) — 术语与翻译规范

---

## 8. 不要做

- 不要在游戏运行时覆盖 DLL/PCK。
- 不要在入库文件里写本机绝对路径（用 `local.props`）。
- 不要把 `bin/`、`obj/`、`.godot/`、日志、`dist/`、`backup/` 提交。
- 不要用 `System.Random` / 时间种子做游戏逻辑随机。
- 不要擅自改数值（用户明确不做平衡）。
- 不要改 `STS2Mods.sln`（根级文件归 Git 管理员）。
- **不要用 shell 的 `Get-Content`/`Set-Content` 批量改本项目的中文文档**：PowerShell 会把 UTF-8 当 GBK 读，写回就成乱码（2026-12-14 已踩过）。批量文本替换用 `[System.IO.File]::ReadAllText/WriteAllText` 显式指定 UTF-8，或直接用编辑工具。
