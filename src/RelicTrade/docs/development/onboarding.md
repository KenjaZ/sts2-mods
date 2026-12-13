# 开发者入门 / New Session Onboarding

> 给接手的开发者或新的 AI 会话：先读这一页，再读 [architecture.md](architecture.md) 和 [lessons.md](lessons.md)。

## 1. 你在哪

工作区：

```text
D:\DSH Workspace\Mods
```

唯一 Mod 项目：

```text
D:\DSH Workspace\Mods\src\RelicTrade
```

游戏：

```text
D:\Game\Steam\steamapps\common\Slay the Spire 2
```

Steam 工坊：

```text
D:\Game\Steam\steamapps\workshop\content\2868840
```

当前目标：Slay the Spire 2 **0.114+**（在 0.115.0 public-beta 实测），2–4 人联机休息处遗物交换。
版本 **0.1.0**（已发工坊 `3854831833`）。

## 2. 环境清单

| 项 | 值/路径 |
|---|---|
| OS | Windows |
| .NET SDK | **9.0.305**，`D:\DSH Workspace\Mods\tools\dotnet\dotnet.exe` |
| .NET runtime | 工作区只有 9.0.9；系统只有 6.0；Godot 需要 8，需 `DOTNET_ROLL_FORWARD=Major` |
| Godot | **4.5.1 stable Mono**，`tools\godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe` |
| ilspycmd | `tools\ilspy\ilspycmd.exe` |
| 反编译源码 | `tools\decompiled` |
| 游戏程序集 | `游戏目录\data_sts2_windows_x86_64\sts2.dll` |
| 游戏 API XML | `游戏目录\data_sts2_windows_x86_64\sts2.xml` |
| 构建脚本 | `scripts\build.ps1` / `build.bat` |
| 部署脚本 | `scripts\deploy.ps1` / `deploy.bat` |
| 双开脚本 | `scripts\start-local-*.bat` |
| 测试日志 | `游戏根目录\RelicTradeTest\`（**仅 TEST_BUILD**） |
| 游戏日志 | `%APPDATA%\SlayTheSpire2\logs\godot.log` |
| 发布包 | `dist\RelicTrade-v0.1.0.zip`；上传工作区 `src\ModUpload\RelicTrade\` |
| 测试归档 | `src\TestPilot\out\relic-trade\` |

### 前置 Mod

| Mod | 版本 | 路径 |
|---|---|---|
| RitsuLib | 开发 0.6.18 / 工坊 0.6.21 | 开发 `Mods\STS2-RitsuLib`；工坊 `3747602295` |
| JmcModLib | 1.10.2（要求 ≥1.10.0） | 工坊 `3747526103` |

**不需要单独的 BaseLib**：RitsuLib 自带 BaseLib 兼容层（日志里的 `[BaseLib]` 来自它）。
JmcModLib 是硬依赖：缺少或未启用时 `RelicTrade.dll` 不加载。
发布安装只有两种：工坊订阅，或把 `RelicTrade\` 复制到 `<游戏目录>\Mods\`；不再使用 install.bat。

### 本地文件位置

```text
本地 Mod:   游戏目录\Mods\<ModId>\
工坊 Mod:   <Steam库>\steamapps\workshop\content\2868840\<工坊ID>\
```

## 3. 第一次启动

1. 关闭游戏。
2. 确认游戏 `Mods\STS2-RitsuLib` 和 JmcModLib 存在。
3. 构建测试 DLL（必须 `TestBuild=true`）：

```powershell
$root = 'D:\DSH Workspace\Mods'
$env:DOTNET_CLI_HOME = "$root\tools\dotnet-home"
$env:NUGET_PACKAGES = "$root\tools\nuget-packages"
$env:TEMP = "$root\tools\temp"
$env:TMP = "$root\tools\temp"
$env:APPDATA = "$root\tools\appdata\Roaming"
$env:LOCALAPPDATA = "$root\tools\appdata\Local"
$env:NO_PROXY = '*'; $env:HTTP_PROXY = ''; $env:HTTPS_PROXY = ''

& "$root\tools\dotnet\dotnet.exe" build "$root\src\RelicTrade\RelicTrade.csproj" `
  -c Debug --no-restore -m:1 -p:UseSharedCompilation=false `
  -p:CopyModOnBuild=false -p:RitsuLibAutoCopy=false -p:RunPckExport=false `
  -p:TestBuild=true /nodeReuse:false
```

4. 部署 DLL：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\deploy.ps1 -Projects RelicTrade
```

5. 如果改了 PNG/本地化，必须导出 pck：

```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
$env:DOTNET_ROOT = 'D:\DSH Workspace\Mods\tools\dotnet'
$godot = 'D:\DSH Workspace\Mods\tools\godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe'
& $godot --headless --path 'D:\DSH Workspace\Mods\src\RelicTrade' `
  --export-pack 'BasicExport' 'D:\DSH Workspace\Mods\tools\temp\RelicTrade.pck'
```

再把 pck 复制到 `游戏目录\Mods\RelicTrade\RelicTrade.pck`（或 `src\ModUpload\RelicTrade\content\` 用于上传）。

> 交接副本的 `scripts/build.ps1` 已支持 `-TestBuild`，并设置 roll-forward。若 Godot 直接写游戏目录失败，先导出到 `tools\temp`，再复制 pck。

6. 启动游戏，Mod 列表应看到 `Relic Trade 0.1.0`，日志出现：

```text
[RelicTrade] RelicTrade 0.1.0 initialized.
```

## 4. API 和文档索引

### 本 Mod 文档

- [architecture.md](architecture.md)
- [ui-and-assets.md](ui-and-assets.md)
- [testing-and-logs.md](testing-and-logs.md)
- [lessons.md](lessons.md)
- [handoff.md](handoff.md)

### 游戏 API

优先顺序：

1. **XML 文档**：`游戏目录\data_sts2_windows_x86_64\sts2.xml`
2. **反编译 C#**：`tools\decompiled`（例如 `TradeManager` 参考了 `RestSiteSynchronizer`、`Player`、`MendRestSiteOption`）
3. **ilspy 单类型**：

```powershell
$root='D:\DSH Workspace\Mods'
$env:DOTNET_ROOT="$root\tools\dotnet"
$env:PATH="$root\tools\dotnet;$env:PATH"
$env:DOTNET_ROLL_FORWARD='Major'
$dll='D:\Game\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64\sts2.dll'
& "$root\tools\ilspy\ilspycmd.exe" -t 'MegaCrit.Sts2.Core.Entities.Players.Player' $dll
```

常用类型：

```text
MegaCrit.Sts2.Core.Runs.RunManager
MegaCrit.Sts2.Core.Runs.RunState
MegaCrit.Sts2.Core.Multiplayer.Game.RestSiteSynchronizer
MegaCrit.Sts2.Core.Entities.Players.Player
MegaCrit.Sts2.Core.Entities.RestSite.RestSiteOption
MegaCrit.Sts2.Core.Models.RelicModel
MegaCrit.Sts2.Core.Commands.RelicCmd
MegaCrit.Sts2.Core.Commands.PlayerCmd
MegaCrit.Sts2.Core.Nodes.Rooms.NRestSiteRoom
MegaCrit.Sts2.Core.Platform.PlatformUtil
```

### 前置 Mod API

| 资源 | 路径/链接 |
|---|---|
| RitsuLib API XML | 游戏 `Mods\STS2-RitsuLib\compat\0.114.0\STS2-RitsuLib.Runtime.xml`；工坊 `3747602295\compat\0.114.0\` |
| RitsuLib Shared/UI/Settings XML | `Mods\STS2-RitsuLib\shared\*.xml` |
| RitsuLib 文档 | https://sts2-ritsulib.ritsukage.com/guide/getting-started |
| RitsuLib GitHub | https://github.com/BAKAOLC/STS2-RitsuLib |
| Sidecar 网络文档 | https://tutorials.sts2modding.com/en/docs/04-ritsulib/04-31-network-multiplayer/ |
| JmcModLib API XML | 工坊 `3747526103\JmcModLib.Runtime.xml` |
| JmcModLib 工坊 | https://steamcommunity.com/workshop/filedetails?id=3747526103 |
| JMC Mods / 示例 | https://github.com/JMC2002/STS2_Mods_Link |
| Jmc BuildTools 说明 | `工坊 3747526103\BuildTools\README.md` |

### 引擎/官方文档

| 资源 | 链接 |
|---|---|
| Godot 4.5 文档 | https://docs.godotengine.org/en/4.5/ |
| .NET 9 文档 | https://learn.microsoft.com/dotnet/ |
| Harmony 文档 | https://harmony.pardeike.net/ |
| STS2 ModTemplate | https://github.com/Alchyr/ModTemplate-StS2 |
| STS2 Modding Basics | https://github.com/Alchyr/ModTemplate-StS2/wiki/Modding-Basics |
| RitsuLib 中文社区教程 | https://tutorials.sts2modding.com/ |
| STS2 Steam 新闻/补丁 | https://store.steampowered.com/news/app/2868840 |

## 5. 代码入口

| 文件 | 作用 |
|---|---|
| `RelicTradeCode/Entry.cs` | Mod 初始化：Harmony、Jmc 配置、RitsuLib、TradeManager、TestCheats |
| `Trade/TradeManager.cs` | 主机权威状态机 + 本地 session + 网络 message + commit + 超时/碰撞 |
| `Trade/TradeNetMessage.cs` | Sidecar 消息 DTO |
| `Trade/TradeConfig.cs` | 价格计算 record |
| `Trade/TradeSettings.cs` | JmcModLib `[Config]` 配置 |
| `Trade/TradeEligibility.cs` | 遗物可交易性、队友资格 |
| `UI/RelicTradeOption.cs` | 休息处选项、标题/描述/OnSelect |
| `UI/TradeUi.cs` | 纯代码 UI：Picker/邀请/交易窗/刷新 |
| `UI/TopBarStatus.cs` | 顶部栏“循环箭头 + 下次总价”指示器（RitsuLib 原生按钮） |
| `Integration/RestSiteOptionGeneratePatch.cs` | 把选项注入休息处 |
| `Integration/RestSiteLogPatch.cs` | 测试日志 hook |
| `Integration/TopBarTipPatch.cs` | 顶栏按钮悬停提示改用 `trade_ui` 文案 |
| `Testing/TestCheats.cs` | TEST_BUILD 热键 |
| `Testing/RestSiteTestLog.cs` | JSONL 日志 |
| `Diagnostics/ErrorReport.cs` | 正式版短错误文本 |

## 5.1 `.godot` 是什么

`src/RelicTrade/.godot/` 是 Godot 自动生成的导入/构建缓存：

- `imported/`：PNG 导入后的纹理；
- `mono/temp/bin/`：C# 构建输出；
- `global_script_class_cache.cfg` / `uid_cache.bin`：编辑器缓存。

它不是源码，不进包；关闭编辑器后可删除，重新构建会再生。`images/**/*.import` 要保留。`docs/.gdignore` 让 Godot 忽略 docs 下的设计图。

## 6. 当前交接状态

见 [handoff.md](handoff.md)。简短版：

- 最新源码：0.1.0 已发布；2/3/4 人交易、并发、存档点计数恢复均已验证。
- 发布包在 `dist\RelicTrade-v0.1.0.zip`；工坊 `3854831833`（private 待审核）。
- 仍属接受风险：断线、玩具盒/木札并发、免费模式未单独实测。

## 7. 不要做

- 不要在游戏运行时覆盖 DLL/PCK。
- 不要把测试日志、`backup/`、`RelicTradeTest/`、测试用 `install_state.txt` 放进发布包。
- 不要在 pck 里放同名 `settings_ui.json` / `rest_site_ui.json`。
- 不要把 `Player.NetId` 当成 Steam 昵称；昵称用 `PlatformUtil.GetPlayerNameRaw(platform, netId)`。
- 不要假设 `RelicCmd` 会自动跨端同步；每端都要应用 commit。
- 不要用 `Free()` 在 Godot 信号回调里销毁节点。
