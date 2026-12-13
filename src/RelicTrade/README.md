# Relic Trade

Slay the Spire 2 联机休息处遗物交换 Mod。**0.1.0 已发布到 Steam 创意工坊**（工坊 ID `3854831833`，2026-12-12）。

- Mod id：`RelicTrade`
- 显示名：`Relic Trade`
- 版本：`0.1.0`
- 游戏：支持 **0.114+**；在 **0.115.0 public-beta** 上完成 2–4 人联机测试
- 依赖：**STS2-RitsuLib 0.6.18+**、**JmcModLib 1.10.0+**（不需要单独的 BaseLib，RitsuLib 内部带兼容层）
- 发布包：`dist\RelicTrade-v0.1.0.zip`；工坊工作区 `src\ModUpload\RelicTrade\`
- 测试产物：`src\TestPilot\out\relic-trade\`（永久留档，含 2/3/4 人测试日志与截图）

## 先读什么

| 文档 | 用途 |
|---|---|
| [docs/development/onboarding.md](docs/development/onboarding.md) | 下一位开发者/新会话的环境、路径、API 入口和启动步骤 |
| [docs/development/architecture.md](docs/development/architecture.md) | 交易状态机、网络协议、主机/客机数据流 |
| [docs/development/ui-and-assets.md](docs/development/ui-and-assets.md) | 所有 UI 函数、PNG 路径、9-patch、稀有度颜色 |
| [docs/development/testing-and-logs.md](docs/development/testing-and-logs.md) | 测试热键、双开、日志、安装包 |
| [docs/development/lessons.md](docs/development/lessons.md) | 已踩过的坑和技术规范 |
| [docs/development/handoff.md](docs/development/handoff.md) | 当前状态、未验证项和下一步 |
| [docs/README.md](docs/README.md) | 文档索引 |

设计/实现原始文档在 [docs/gameplay](docs/gameplay)，美术说明在 [docs/art](docs/art)，本地化说明在 [docs/localization](docs/localization)。

## 目录

```text
src/RelicTrade/
├─ RelicTradeCode/              C# 源码
├─ images/                      运行时 PNG（会被打进 pck）
├─ localization/                zhs/eng 的 trade_ui.json
├─ docs/                        开发、玩法、美术、本地化文档
│  ├─ development/              交接与开发文档
│  ├─ gameplay/                 当前玩法/规则（合并旧 v5/规格）
│  ├─ art/                      设计稿、组件图、生成脚本
│  └─ localization/             文案表与使用规则
├─ scripts/                     构建、部署、启动、双开、校验
├─ packaging/                   开发用安装/卸载脚本（仅本地，不进发布包）
├─ RelicTrade.csproj
├─ RelicTrade.json              Mod 清单
├─ project.godot                Godot 工程
└─ export_presets.cfg
```

`src/RelicTrade` 是唯一源码目录；根目录 `docs/`、`scripts/`、`packaging/` 是历史/构建入口，交接以本目录下的副本为准。

## 构建

工作区使用隔离的 .NET 9 SDK 和 Godot 4.5.1 Mono：

```text
D:\DSH Workspace\Mods\tools\dotnet\dotnet.exe
D:\DSH Workspace\Mods\tools\godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe
```

### 普通测试构建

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

`TestBuild=true` 只用于联机测试：它会编译 `TestCheats`、`UiProbe`、`RestSiteTestLog` 和 TestPilot 反射接入。
**发布构建必须用 `TestBuild=false`**，这些代码会被 `#if TEST_BUILD` / `[Conditional]` 整体剔除，不会写测试日志、不注册测试控件。

### 发布构建（0.1.0 实际使用）

```powershell
$root = 'D:\DSH Workspace\Mods'
$env:DOTNET_ROOT = "$root\tools\dotnet"; $env:DOTNET_ROLL_FORWARD = 'Major'
& "$root\tools\dotnet\dotnet.exe" build "$root\src\RelicTrade\RelicTrade.csproj" `
  -c Debug --no-restore -m:1 -p:UseSharedCompilation=false `
  -p:CopyModOnBuild=false -p:RitsuLibAutoCopy=false -p:RunPckExport=true -p:TestBuild=false
```

产物：`src\RelicTrade\.godot\mono\temp\bin\Debug\RelicTrade.dll`（约 104 KB）与 `RelicTrade.pck`（约 440 KB）。
把 manifest + dll + pck 三个文件放进 `src\ModUpload\RelicTrade\content\`，然后
`src\ModUpload\verify.cmd RelicTrade` 必须全绿再上传。发布流程见 `src\ModUpload\README.md` 与工作区必读 §11。

### 导出 pck

本机 Godot 4.5 Mono 需要 .NET 8 runtime，但机器上只有 .NET 6/9。直接导出会报 `Failed to load compatible .NET runtime`。用 roll-forward：

```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
$env:DOTNET_ROOT = 'D:\DSH Workspace\Mods\tools\dotnet'
$godot = 'D:\DSH Workspace\Mods\tools\godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe'
& $godot --headless --path 'D:\DSH Workspace\Mods\src\RelicTrade' `
  --export-pack 'BasicExport' 'D:\DSH Workspace\Mods\tools\temp\RelicTrade.pck'
```

再把 `RelicTrade.pck` 与 dll、manifest 一起复制到游戏 `Mods\RelicTrade\`（或 `src\ModUpload\RelicTrade\content\` 用于上传）。

> `src/RelicTrade/scripts/build.ps1` 已支持 `-TestBuild` 和 roll-forward；如 Godot 无法直接写游戏目录，先导出到 `tools\temp\RelicTrade.pck`，再复制到客户端/测试包。

### 部署到游戏

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\deploy.ps1 -Projects RelicTrade
```

部署只覆盖：

```text
游戏目录\Mods\RelicTrade\
```

不会修改游戏本体。

## 运行结构

- `RelicTradeOption` 注入休息处选项，标题/描述来自 `trade_ui`。
- `TradeManager` 是主机权威交易状态机：邀请、选择、确认、Commit、超时/断线/碰撞。
- `TradeNetMessage` 是 Sidecar 的统一紧凑消息；主机和客机都通过 RitsuLib Sidecar 收发。
- Commit 时主机先本地应用，再广播；每个客机在本地执行同一份遗物移除/获得和金币扣除，避免 `RelicCmd` 只改本地造成分叉。
- 玩具盒/木札这类 `AfterObtained` 会弹奖励选择的遗物不能阻塞 Commit；当前用 detached obtain，交易窗先关闭，奖励 UI 后弹出。
- `TopBarStatus` 用 RitsuLib 原生顶部栏按钮显示“循环箭头 + 下次交易总价”，仅联机 run 可见；价格变化时靠 `commit` 广播里的 `TradeCount` 同步。

详见 [architecture.md](docs/development/architecture.md)。

## UI 与资源入口

UI 是纯代码构建的 Godot Control，没有 `.tscn` 依赖。

| 函数 | 作用 |
|---|---|
| `TopBarStatus.Initialize()` | 注册顶部栏“循环箭头 + 下次交易总价”指示器（RitsuLib 原生按钮，单人 run 不显示） |
| `TradeUi.ShowPicker(owner, onPick, onCancel)` | 2 列队友格，一屏 4 行；更多队友可滚动；所有队友显示，不能交易的置灰并显示原因 |
| `TradeUi.ShowInvite(from, price, share, onResponse)` | 邀请弹窗，按钮在底部 |
| `TradeUi.ShowWindow()` | 交易主窗，左右遗物图标格 + 中间循环箭头价格 |
| `TradeUi.UpdateWindow()` | 复用根节点重建内容 |
| `TradeUi.CloseAll()` | 关闭 UI（QueueFree，不在信号里 Free） |

运行时资源：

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

面板 9-patch margin 48，按钮纹理 margin 24；遗物格图标直接读 `RelicModel.Icon`，不单独出图。

完整映射见 [ui-and-assets.md](docs/development/ui-and-assets.md)。

## 测试

- `TEST_BUILD` 才编译热键/日志。
- `Ctrl+F6` 1 HP（host/单机）
- `Ctrl+F7` 击杀
- `Ctrl+F8` host 广播测试遗物
- `Ctrl+F9` 自动 1 HP 开关；默认关闭，host 按会同步两端

双开：

```text
scripts/start-local-both.bat       复用存档：host Load 后按任意键再启动 client
scripts/start-local-both-new.bat   新开一局
```

日志（**仅 TEST_BUILD**；发布版不写这些日志）：

```text
游戏根目录\RelicTradeTest\run_<时间>_<Host|Client>_<NetId>_<后缀>.log
%APPDATA%\SlayTheSpire2\logs\godot.log
```

测试归档在 `src\TestPilot\out\relic-trade\`，不要放进发布包。详见 [testing-and-logs.md](docs/development/testing-and-logs.md)。

## `.godot` 和导入缓存

`src/RelicTrade/.godot/` 是 Godot 自动生成的导入/构建缓存，包含：

- `.godot/imported/`：PNG/资源的导入纹理；
- `.godot/mono/temp/bin/`：C# 构建输出；
- `global_script_class_cache.cfg`、`uid_cache.bin` 等缓存。

它**不是源码，不会进测试包**。关闭 Godot/游戏后可以删除，下一次构建会重新导入；删除后首次构建会慢一些。  
`images/**/*.import` 是资源导入元数据，和 PNG 一起保留，不要手动删。

`docs/.gdignore` 让 Godot 忽略交接文档目录，避免 `docs/art` 设计 PNG 被导入并打进 pck。

## 硬规则

1. **不要**在 pck 中放 `localization/<lang>/settings_ui.json` 或 `rest_site_ui.json`。同名表会覆盖原版，导致菜单显示原始 key。
2. 所有 Mod 文案只放 `trade_ui.json`；休息处标题走 `IModRestSiteOptionCustomTitle`。
3. 改 UI 后必须重新导出 pck；只部署 DLL 不会更新 PNG/文案。
4. 不要用 `Free()` 在 Godot 按钮信号里销毁父节点；用复用根节点 + `RemoveChild` + `QueueFree`。
5. 主机/客机状态必须都应用同一份 commit；不能只改主机本地。
6. 交易邀请必须在金币/行动/遗物校验后再发送，且拒绝要记录原因。
7. 发布前确认 `RelicTrade.json` 的依赖版本、`min_game_version` 和 `TEST_BUILD` 构建配置。

## 当前状态

0.1.0 已发布（创意工坊 `3854831833`，`private` 待审核）。

已验证：

- 2 / 3 / 4 人联机交易闭环：邀请、选择、确认、扣款、遗物互换；
- 并发：两对同时交易按提交顺序结算；一方窗口开着时另一对成交，窗口保留并按新价结算；
- 四人同时发起最多形成两笔并行会话，取消后 `sessions=0 / locks=0`，无跨会话串台；
- 价格 50 起、每笔 +50，双方各付一半；顶栏价格与交易窗同步；
- 存档/读档：成交次数按最后一次真实存档点恢复（`trade_run_save` / `trade_run_reset restored=N`），
  存储走 `ModStorage.For("RelicTrade")`；
- 重复遗物、稀有度不符、金币不足、无行动等失败路径不扣款、不产生 commit。

已知限制（已接受）：断线、玩具盒/木札与他人的并发提交、免费模式（价格 0）只做了代码审查未单独实测；
读档恢复到的是最后存档点，而不是“读档瞬间”的内存状态。

详见 [handoff.md](docs/development/handoff.md)。
