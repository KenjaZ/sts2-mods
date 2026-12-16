# 单人测试环境（TestPilot 版）

> 适用于任何单机测试的 mod，不需要第二份游戏副本。
> 配套脚本：`src\TestPilot\scripts\singleplayer.ps1`。
> 目标：**不碰真实 Steam 存档、不弹教程、不自动续旧存档、不弹全屏、mod 列表可控**。

## 0. 一句话版本

一份离线副本（`--force-steam=off --clientId=<id>`）+ **全解锁且没有 current_run 的档案** + 窗口化 1280×720 + 需要的 mod；
要直接开局就 `-Action run`（单人模式 → 标准模式 → 选角色 → 确认）。

## 1. 目录：别放错层

| 路径 | 用途 |
|---|---|
| `%APPDATA%\SlayTheSpire2\steam\<steamid>\profile1\saves\` | **真实 Steam 存档，只读，绝不写** |
| `%APPDATA%\SlayTheSpire2\default\<clientId>\` | `--force-steam=off --clientId=<id>` 的离线档案根 |
| `...\default\<clientId>\settings.save` | 按键/语言/mod 启用列表/**fullscreen** |
| `...\default\<clientId>\modded\profile1\saves\` | **装了 mod 后实际读写这里** |
| `...\default\<clientId>\modded\profile.save` | 当前 profile 指针 |

可选 clientId 用 1001–1004 任意一个；脚本默认 **1004**。
不同 clientId = 不同档案；想互相隔离就用不同 id。

## 2. 档案准备（避免新存档 / 教程 / 旧存档）

```powershell
powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action prepare
```

脚本会：

1. 优先从 `steam\<steamid>\modded\profile1\saves`（Mod 模式的当前进度）拷 `progress.save`、`prefs.save` 到 `default\<clientId>\modded\profile1\saves`；找不到 modded 才退回 `steam\<steamid>\profile1\saves`；
2. 删除该目录下的 `current_run.save` / `current_run.save.backup`（否则启动会变成“继续游戏”/自动进旧档）；
3. 把 `default\<clientId>\settings.save` 的 `fullscreen` 设为 `false`（避免游戏窗口变全屏）；
4. 不碰真实存档。

> 教程提示（FTUE）来自空档案；拷了真实 `progress.save` 就不会再弹。
> 如果还在弹，确认拷的是 `modded\profile1\saves`，不是上一级 `profile1\saves`。
>
> 注意：普通 `profile1\saves` 可能停在旧版本（旧 schema）。用新版本启动时会触发版本迁移，新增内容会变成"已发现、待揭示"的历史节点，主菜单「单人模式」因此变灰。优先拷 `modded\profile1\saves` 可避免。

## 3. mod 列表

```powershell
powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action mods `
    -DisableMods SpireAdvisor `
    -EnableMods  YourMod,STS2-RitsuLib,JmcModLib
```

- 把 `YourMod` 换成被测 mod 的 id；
- 默认关掉 `SpireAdvisor`（它会刷 manifest 解析报错）；
- `Sts2Bridge` 不需要写进 `-EnableMods`：`-Action start/run` 会调用 `Install-Bridge` 并自动启用；
- 改 `settings.save` 时游戏必须关着（退出时会被覆盖）。

## 4. 启动参数

```powershell
powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action start   # 只到主菜单
powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action run     # 并直接开一局
```

固定参数：

```text
--force-steam=off --clientId=<id> --windowed --resolution 1280x720 --log
```

- `--force-steam=off` + `--clientId`：走离线测试档案，**不碰 Steam 真存档**；不要省略；
- `--windowed --resolution 1280x720`：强制窗口化，避免全屏；
- `--log`：写 `%APPDATA%\SlayTheSpire2\logs\godot*.log`，排查必备；
- **没有 `--fastmp`**：单人模式不需要 host/join。

不要从 Steam 直接启动游戏测试（那样会用真实档案，可能全屏）。

## 5. 开一局

`-Action run` 的流程（脚本自动做，也可以手动按同样顺序点）：

1. 等主菜单 `NMainMenu`；
2. 点 **单人模式**（`MainMenuTextButtons/SingleplayerButton`）；
3. 点 **标准模式**（`SingleplayerSubmenu/ButtonContainer/StandardButton`）；
4. 等 `NCharacterSelectScreen`；
5. 点第一个角色（`CharSelectButtons/ButtonContainer/CharSelectButton`），再点 **确认**（`ConfirmButton`）；
6. 等 `inRun=true`（通常进 `NEventRoom` / `NMapScreen`）。

如果主菜单只有“继续游戏/放弃当前游戏”而没有“单人模式”，说明档案里还有 `current_run.save`：

```powershell
powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action stop
powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action prepare
powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action run
```

`start` 也会在启动前删掉 `current_run.save*`，所以正常不会遇到。

## 6. 驱动方式

和多人一样，优先 plan，单步用 `Invoke-Call`：

```powershell
. 'D:\DSH Workspace\Mods\src\TestPilot\_env.ps1'
. 'D:\DSH Workspace\Mods\src\TestPilot\_bridge.ps1'

Invoke-Call -Command state -Json '{"detail":"summary"}' -Player '1004'
Invoke-Plan @(
  @{ press = 'RootSceneContainer/MainMenu/MainMenuTextButtons/SingleplayerButton'; player = '1004'; timeout = 8; optional = $true },
  @{ console = 'gold 100'; player = '1004' },
  @{ wait = 'idle'; player = '1004'; timeout = 10 }
)
```

计划步骤、`call` 的注意事项见 [multiclient-setup.md](multiclient-setup.md) §5；单人同样适用（只是把 `player` 固定成同一个 clientId）。

## 7. 收尾

```powershell
powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action stop
```

会杀掉所有 `SlayTheSpire2`、移除测试桥、清 `bridge\instances\*.json`。
需要保留这一局存档做“继续/读档”测试时，**不要**先 `prepare`；直接 `stop` 后再手动 `start`。

## 8. 症状 → 原因对照

| 症状 | 原因 | 修法 |
|---|---|---|
| 启动就进旧存档 / 只有“继续” | 档案有 `current_run.save` | `-Action prepare`（或 `start` 会先删） |
| 弹教程提示（FTUE） | 档案是空的/没解锁 | 确认 `progress.save` 拷到了 `modded\profile1\saves` |
| 游戏变全屏 | `settings.save` 的 `fullscreen=true`，或从 Steam 启动 | 脚本 `prepare` 会改 `false`；只用脚本启动 |
| 没有“单人模式” | 有残留单人存档/覆盖层 | `stop` → `prepare` → `run` |
| 脚本点不到按钮 | 游戏还在加载、或主菜单被弹窗挡住 | 看 `-Action status` 的 screen；等 `NMainMenu` |
| 启动后脚本报 game did not become reachable | bridge 没装上/没启动，或游戏卡加载 | 确认 `Mods\Sts2Bridge` 存在（`start` 会装）；看 `godot.log` |
| 存档进了真实 Steam 档案 | 少了 `--force-steam=off` / `--clientId` | 只用脚本启动，别双击 exe/Steam |

## 9. 文件

- `src\TestPilot\scripts\singleplayer.ps1` — prepare / mods / start / run / stop / status
- `src\TestPilot\scripts\multiclient.ps1` — 多人版（对照）
- `src\TestPilot\_env.ps1` — `Start-TestCopy` / `Stop-TestCopies` / `Set-ModEnabled` / `Install-Bridge`
- `src\TestPilot\_bridge.ps1` — `Invoke-Plan` / `Invoke-Call` / `Invoke-BridgeJson`
- 日志与归档：`src\TestPilot\out\<ModName>\<日期>-<标签>\`
