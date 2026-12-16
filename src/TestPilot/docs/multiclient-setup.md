# 多开联机测试环境（TestPilot 版）

> 通用说明：适用于任何需要在 2–4 个独立副本里联机测试的 mod，不依赖具体 mod 的玩法。
> 配套脚本：`src\TestPilot\scripts\multiclient.ps1`。
> 单人测试请看：[singleplayer-setup.md](singleplayer-setup.md)。
> 目标：**不碰真实 Steam 存档、不弹教程、不自动进旧存档、各副本 mod 集合一致、加入顺序正确**。

## 0. 一句话版本

每个副本 = 独立的 `clientId` + **全解锁且没有 current_run 的档案** + **完全一致的 mod 列表**；
启动顺序 = `host 先建好房间停在角色选择 → 客户端依次 --fastmp=join`。

## 1. 目录：为什么有两个位置

| 路径 | 用途 |
|---|---|
| `%APPDATA%\SlayTheSpire2\steam\<steamid>\profile1\saves\` | **真实 Steam 存档，只读，绝不写** |
| `%APPDATA%\SlayTheSpire2\default\<clientId>\` | `--force-steam=off --clientId=<id>` 的离线档案根 |
| `...\default\<clientId>\settings.save` | 该副本的按键/语言/**mod 启用列表** |
| `...\default\<clientId>\modded\profile1\saves\` | **装了 mod 的游戏实际读写这里**（不是上一级 `profile1`） |
| `...\default\<clientId>\modded\profile.save` | 当前 profile 指针 |

踩坑记录：把 `progress.save` 拷到 `default\<id>\profile1\saves` 是不生效的，modded 游戏读的是 `modded\profile1\saves`。

## 2. 档案准备

```powershell
powershell -File src\TestPilot\scripts\multiclient.ps1 -Action prepare
```

脚本对每个 `clientId` 会：

1. 优先从 `steam\<steamid>\modded\profile1\saves`（Mod 模式的当前进度）拷 `progress.save`、`prefs.save` 到 `default\<id>\modded\profile1\saves`；找不到 modded 才退回 `steam\<steamid>\profile1\saves`；
2. 删除该目录下的 `current_run.save` / `current_run.save.backup`；
3. 不碰真实存档。

> 教程提示（FTUE）来自**空档案**；拷了真实 `progress.save` 就不会再弹。
> 如果还弹，先确认是不是少了 `modded\` 这一段。

## 3. 统一 mod 列表

```powershell
powershell -File src\TestPilot\scripts\multiclient.ps1 -Action mods `
    -DisableMods SpireAdvisor,QuickSL `
    -EnableMods  Sts2Bridge,YourMod,STS2-RitsuLib,JmcModLib
```

（把 `YourMod` 换成被测 mod 的 id；列表里的每一项都要在四个副本上一致。）

- 所有副本的启用列表必须**完全一致**，否则握手阶段 `ModMismatch` 直接踢人：
  `Mods that local has that remote does not: ...`；
- `SpireAdvisor` 会刷一堆 manifest 解析报错，测试时建议关掉；
- 改 `settings.save` 时游戏必须关着（退出时会被覆盖）；
- `Sts2Bridge` 是测试专用桥：`start` 前由 `Install-Bridge` 拷进 `<game>\Mods\Sts2Bridge`，`stop` 时移除。

## 4. 启动参数与顺序

```powershell
powershell -File src\TestPilot\scripts\multiclient.ps1 -Action start
```

参数固定为：

```text
--force-steam=off --clientId=<id> --windowed --resolution 1280x720 --fastmp=host|join --log
```

- 分辨率统一 **1280x720 窗口化**：多窗口同屏可控，`screenshot {"maxWidth":1280}` 也正好；
- `--log` 写 `%APPDATA%\SlayTheSpire2\logs\godot*.log`，排查必备；
- **不要**省略 `--clientId`，否则会落到 `steam\<steamid>` 真存档。

顺序：

1. host 启动，等主菜单 `NMultiplayerSubmenu`；
2. 若只剩“读档多人游戏/放弃多人存档/加入” → 说明有残留多人存档，先**放弃**；
3. 点“创建” → “标准模式”，host 停在 `NCharacterSelectScreen`；
4. 再逐个启动客户端（`--fastmp=join`），每个等到 `NCharacterSelectScreen` 再起下一个。

host 没进角色选择就起客户端，必然“连接超时”。

**读档（继续多人存档）**：主菜单“读档多人游戏”要求 `localPlayerId` 出现在存档的 players 里；
离线 host 在 run 里的 netId 是 **1**，所以要用 `--clientId=1` 启动 host（用 1001 会报“失效存档”）。
流程：Load → Confirm（host 变 Unready，等待）→ 客户端 `--fastmp=join` 进入读档界面 → Confirm → 读档进入 run。
另外“保存并退出”本身不写 run 文件；只有进入新房间/新地图点时才写盘。

## 5. 驱动方式：优先 plan，单步用 call

### 5.1 plan：一次提交一串动作

`sts2-mcp plan <file.json>` 把一串动作交给工具连续执行，**每一步可以带自己的 `player`**，
这是多副本协作最省事的方式（建大厅、依次确认、固定流程都写成一个计划）。

```json
[
  {"press": "ModalContainer/GenericPopup/VerticalPopup/YesButton", "player": "1001", "timeout": 4, "optional": true},
  {"press": "RootSceneContainer/MainMenu/Submenus/MultiplayerSubmenu/ButtonContainer/HostButton", "player": "1001", "timeout": 8, "optional": true},
  {"press": "RootSceneContainer/MainMenu/Submenus/MultiplayerHostSubmenu/ButtonContainer/StandardButton", "player": "1001", "timeout": 8, "optional": true},
  {"wait": "idle", "player": "1001", "timeout": 20},
  {"console": "gold 100", "player": "1002"}
]
```

- `press` / `console` / `wait` / `expect` / `screenshot` 是计划步；每步的 `player` 决定在哪份副本执行；
- `optional: true`：控件不在就跳过（清理旧弹窗/残留存档最有用）；
- `timeout`：这一步最多等多久；
- `wait` 支持 `idle` / `my_turn` / `turn_ended` / `combat_over` / `room` / `screen`；
- `expect` 是断言，失败会停计划并说明原因；
- 计划是文件，**天然绕开 PowerShell 5.1 的 JSON 引号问题**。

命令行：`sts2-mcp plan <file> [默认player]`；PowerShell 里用 `_bridge.ps1` 的
`Invoke-Plan @( @{...}, @{...} )` 直接传数组即可，它会写成临时 JSON 再调用。

### 5.2 call：单步读写

```powershell
. 'D:\DSH Workspace\Mods\src\TestPilot\_env.ps1'
. 'D:\DSH Workspace\Mods\src\TestPilot\_bridge.ps1'

Invoke-Call -Command screen -Player '1002'          # 等价于 call screen '{}' 1002
Invoke-Call -Command texts  -Json '{"max":50}' -Player '1001'
```

注意：

- 内联 JSON 含空格/引号会被 PowerShell 拆参数；复杂内容用 plan 文件，
  或 `_bridge.ps1` 的 `Invoke-BridgeJson`（自己拼 argv，保留引号）；
- `press` 对 disabled 控件默认返回 NotYet（plan 会重试到超时）；**不要用 `force` 绕过**，
  否则按钮可能静默无效；
- `press` 的 id 里可能出现 Godot 自动名 `@Control@NNN`，同一屏重建后编号会变；
  点原生按钮优先**文本 + `expectText`**，不要缓存旧路径；
- `texts` 的 path 和 `press` 的根不一致，不要直接把 `texts.path` 喂给 `press`。

## 6. 收尾

```powershell
powershell -File src\TestPilot\scripts\multiclient.ps1 -Action stop
```

会杀掉所有 `SlayTheSpire2`、移除测试桥、清 `bridge\instances\*.json`。
测试期间改过的全局 mod 配置（如有）记得手动还原。

## 7. 症状 → 原因对照

| 症状 | 原因 | 修法 |
|---|---|---|
| 启动就进旧存档 / 只剩“继续” | 档案里有 `current_run.save` | 删 `modded\profile1\saves\current_run.save*` |
| 蹦教程提示（FTUE） | 档案是空的/没解锁 | 拷真实 `progress.save` 到 `modded\profile1\saves` |
| 多人菜单没有“创建”，只有读档/放弃/加入 | 有残留多人存档 | 放弃多人存档 |
| 客户端连接超时 | host 还没点“创建→标准模式” | 先让 host 停在角色选择 |
| 进房就被踢，日志 `ModMismatch` | 两端 mod 集合不同 | 统一 mod 列表后重开 |
| 黑屏/卡加载 | 游戏在等某个 peer 的战斗同步 | 看主机日志 `CombatStateSynchronizer` 缺哪个 peer |
| 按了按钮没反应 | 按钮 disabled（工具返回 NotYet，plan 会一直重试到超时）；或用了重建前的 `@Control@` 路径 | 先查 `enabled`；改用文本 + `expectText`；别用 `force` 硬按 |
| 读档报“失效存档！” | host 的 `--clientId` 不在存档 players 里（离线 host 的 run netId 是 1） | 读档时用 `--clientId=1` |
| 覆盖 DLL 失败/游戏崩溃 | 游戏还开着，DLL 被占用 | 先 `-Action stop` 再部署 |

## 8. 文件

- `src\TestPilot\scripts\multiclient.ps1` — prepare / mods / start / stop / status（start 用 plan 走大厅）
- `src\TestPilot\plans\` — 通用 plan 示例（`press`/`console`/`wait` 的写法）
- `src\TestPilot\scenarios\combat-smoke.ps1` — 战斗冒烟示例
- `src\TestPilot\_env.ps1` — `Invoke-Sts2` / `Start-TestCopy` / `Stop-TestCopies` / `Set-ModEnabled` / `Install-Bridge`
- `src\TestPilot\_bridge.ps1` — `Invoke-Plan`（首选）/ `Invoke-Call` / `Invoke-BridgeJson`（一次性内联 JSON）
- 日志与归档：`src\TestPilot\out\<ModName>\<日期>-<标签>\`
