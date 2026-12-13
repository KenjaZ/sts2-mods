# TestPilot 交接文档：多开模拟点击的 mod 测试工具

> 状态：方案已定，待实现（Phase 0 未执行完）
> 目标读者：接手开发的新会话 / 新开发者
> 最后更新：2026-12-11
> 相关项目：`D:\DSH Workspace\Mods\src\RelicTrade`（被测 mod，不是本工具的一部分）

---

## 0. 一页结论

**不要从零开发。** 社区已经有 `sts2-mcp` + `Sts2Bridge`，功能覆盖「本地 1–4 开 / 模拟点击 / 读状态 / 跳房间 / 断言 / 截图」，MIT 协议，独立 dev mod，耦合低。

本项目的实际工作量是：

1. 把 `sts2-mcp` 在 **游戏 0.114.0** 上跑通（上游只在 0.107.1 / 0.111.0 验证过）；
2. 给被测 mod 加**可寻址的节点名**和一个只读状态控制台命令；
3. 写场景脚本（plan）和日志断言；
4. 双人跑通后扩到 4 人；
5. 只有在 bridge 缺能力时才 fork 补丁，**不重写**。

操作层可以借鉴 SpireAdvisor 的写法（`Clickable` 判定 + 屏幕容器遍历 + `FindAll<T>` + `ForceClick`），见 §3 末节；它不是决策层的替代品，只是把「点得中」这件事做稳。

---

## 1. 目标与非目标

### 目标

- 在本机同时启动 2（后续 4）个游戏副本，组成离线联机局。
- 由外部脚本驱动：点休息处选项、选队友、接受邀请、选遗物、确认、取消。
- 断言交易结果：金币变化、遗物交换、`tradeCount`、价格同步。
- 可重复：同一场景跑多次结果一致；失败时能定位到具体步骤。
- 通用：不写死 RelicTrade，任何 mod 都能用同一套点击/状态能力。

### 非目标

- 不做 AI 自动爬塔（那是 SpireAdvisor 的事）。
- 不做无头（headless）战斗测试（那是 TestTheSpire 的事）。
- 不修改游戏本体文件；不碰玩家真实存档（profile1）。
- 不把测试代码打进正式发布包。

---

## 2. 环境事实（已核实）

| 项 | 值 |
|---|---|
| 工作区 | `D:\DSH Workspace\Mods` |
| 游戏 | `D:\Game\Steam\steamapps\common\Slay the Spire 2`（public-beta **0.114.0**） |
| 被测 mod | `D:\DSH Workspace\Mods\src\RelicTrade`（`RelicTrade 0.1.0-test`） |
| 游戏 mods 目录 | `<游戏目录>\Mods\<ModId>\` |
| .NET SDK | `D:\DSH Workspace\Mods\tools\dotnet\dotnet.exe`（9.0.305） |
| 反编译/查 API | `tools\ilspy\ilspycmd.exe` + `<游戏目录>\data_sts2_windows_x86_64\sts2.dll` / `sts2.xml` |
| 游戏日志 | `%APPDATA%\SlayTheSpire2\logs\godot<timestamp>.log`（每次启动一个） |
| Mod 测试日志 | `<游戏目录>\RelicTradeTest\run_<时间>_<Host\|Client>_<NetId>_<suffix>.log`（JSONL） |
| 依赖 | RitsuLib 0.6.18、JmcModLib 1.10.2 |

### 游戏自带的开发启动参数（关键）

| 参数 | 作用 |
|---|---|
| `--force-steam=off` | 离线模式，用独立测试 profile，不碰 Steam、成就、云存档 |
| `--clientId=1001` | 选哪套离线 profile（1001/1002/1003/1004 各一份） |
| `--fastmp=host` | 直接进联机大厅并开房 |
| `--fastmp=join` | 加入本机 host |
| `--windowed --resolution 1280x720` | 窗口化，方便多开 |
| `--log` | 写游戏日志 |

离线 profile 位置：`%APPDATA%\SlayTheSpire2\default\<clientId>\`。

> 现有 `src\RelicTrade\scripts\start-local-*.bat` 少了 `--force-steam=off`，需要补上，否则可能仍走 Steam 账号。

### 已确认的游戏内机制

- **控制台命令可注册**：`DevConsole` 构造时执行
  `AbstractConsoleCmdSubtypes.All.Concat(ReflectionHelper.GetSubtypesInMods<AbstractConsoleCmd>())`，
  即**自动扫描已加载 mod 程序集**里 `AbstractConsoleCmd` 的子类（需无参构造）。
  基类：`MegaCrit.Sts2.Core.DevConsole.ConsoleCommands.AbstractConsoleCmd`
  （`CmdName` / `Args` / `Description` / `IsNetworked` / `DebugOnly` / `Process(Player?, string[])` → `CmdResult`）。
- **UI 可以进程内点击**：`NClickableControl.ForceClick()`；或 `EmitSignal(SignalName.Pressed)`。
  SpireAdvisor 与 Sts2Bridge 都是这么做的，不依赖 OS 输入。
- **游戏自带 AutoSlay**（`--autoslay`、`ScenarioRunner`、`RestSiteRoomHandler`）：单人向，不能驱动两人交易，本项目不用它。

---

## 3. 已有方案评估：`sts2-mcp` + `Sts2Bridge`

- 仓库：<https://github.com/MrNice/sts2-modding-kit>（MIT）
- NuGet：<https://www.nuget.org/packages/sts2-mcp>（0.1.0，.NET tool）
- 同仓库的 `skills/sts2-coop-testing/SKILL.md` 写清了离线多开与日志排错，建议先读。

### 能力对照

| 需求 | 它提供 |
|---|---|
| 独立 dev mod | `Sts2Bridge`，只在 `--force-steam=off` 或 `--sts2-bridge` 时生效 |
| 本地多开 | `launch` 起 1–4 份离线副本（1001–1004），host + joiner |
| 模拟点击 | `press`（`id` 来自 `buttons`，或 `text` = 按钮文本**或节点名**） |
| 读状态 | `state` / `look` / `screen` / `buttons` / `tree` / `node` / `events` |
| 跳房间 | `goto`：shop / **rest site** / fight / event / act |
| 场景 | `plan`：press / play / end_turn / console / wait / expect / screenshot / speed / handoff |
| 截图 | `screenshot`（png，限宽） |
| 控制台 | `console`（`gold` / `card` / `relic` / `room` / `godmode` …） |
| 无网络接入 | 文件队列 `bridge/queue/<clientId>/in`（`tools/sts2q.py` 封装） |
| 安全 | 只监听 127.0.0.1；连接需 `%APPDATA%\SlayTheSpire2\bridge\instances\<pid>.json` 里的随机 token |

### 已知缺口（本项目要补的）

1. **版本**：上游验证到 0.111.0；我们是 0.114.0。`sts2-mcp setup` 会用本机程序集重新编译 bridge，编译期可过；**运行期成员改名**仍需冒烟。
2. **4 人**：作者自述「超过两份本地副本未验证」。
3. **自定义 UI 的可寻址性**：RelicTrade 的遗物格是纯图标 `Button`（`Text=""`），没有稳定 `Name`，`press` 按文本找会退化成 `Button`/`Button2` 这种不稳定名字。**必须给节点命名**（见 6.1）。
4. **断言字段**：`expect` 只认识它的通用状态（金币、血量、手牌）。交易状态要靠我们自己的日志或控制台命令。

### SpireAdvisor 的操作层：值得借鉴的部分

SpireAdvisor（本机 `Mods\SpireAdvisor\SpireAdvisor.dll`，装的是 **1.7.4**，GitHub 最新 1.8.0；MIT）虽然整体是
「AI 决策 + 自动爬塔」，但它的**操作层**正好补上 sts2-mcp 的短板：`press` 靠文本/id，而文本会重复
（两个「确认」）、图标按钮没文本。

它的做法（`SpireAdvisor.Game.Assist`，反编译可查）：

| 环节 | 实现 |
|---|---|
| 点击入口 | `NClickableControl.ForceClick()`；个别控件用 `EmitSignal(SignalName.Pressed)` 或子节点 `Hitbox.ForceClick()` |
| 可点判定 | `Clickable(Control)`：`IsInstanceValid` + `IsVisibleInTree()` + `!IsQueuedForDeletion()` +（若是 `NClickableControl`）`IsEnabled` |
| 找屏幕 | `NRun.Instance.RestSiteRoom`、`NOverlayStack.Instance.Peek()`、`NModalContainer.Instance.OpenModal` |
| 找目标 | **不用文本，用模型身份**：`FindAll<NRestSiteButton>(room)` 里取 `x.Option == 目标选项`；确认弹窗直接取 `NVerticalPopup.YesButton/NoButton` |
| 休息处 | 选项按钮 `NRestSiteButton`；继续 `room.ProceedButton` |
| 抗干扰 | `DismissStuckHoverTips()`（悬停提示会盖住按钮、吞掉点击）、`Frames(n)` 等稳定帧 |

它是**两段式**的，这点比「按文本一路 press」更稳：

```text
UiLocator.Find(kind, action, ...)  →  候选列表 UiTarget(Node, role)
                                        role 0 = 主按钮，role 1 = 目标（出牌时的敌人）
Assist.Apply(decision, index)      →  取第 index 个候选 → Clickable 检查 → ForceClick()
```

对应到 sts2-mcp：`buttons`/`look` 就是 Find，`press {"id":...}` 就是 Apply。**差别在定位凭据**：
sts2-mcp 凭文本/节点名，SpireAdvisor 凭**模型对象**（`p.Point == mapPoint`、`b.Option == restOption`）。

#### 原版界面 → 节点入口（可直接拿去写 fallback）

| 界面 | 入口 |
|---|---|
| 出牌 | `HandHolder(card)`（`NCardHolder`）+ `CreatureNode(target)` |
| 喝/弃药水 | `NRun.Instance.GlobalUi.TopBar.PotionContainer.Holders[index]` |
| 结束回合 | `NCombatRoom.Instance.Ui.EndTurnButton` |
| 地图移动 | `NMapScreen.Instance` → `FindAll<NMapPoint>()`，取 `p.Point == 目标 MapPoint` |
| 确认弹窗 | `NModalContainer.Instance.OpenModal as NAbandonRunConfirmPopup` → `_verticalPopup.YesButton/NoButton` |
| 奖励列表 | `NOverlayStack.Instance.Peek() as NRewardsScreen` |
| 选牌奖励 | `NCardRewardSelectionScreen` |
| 休息处 | `NRun.Instance.RestSiteRoom`：`ProceedButton`，或 `FindAll<NRestSiteButton>()` 按 `b.Option == 选项` |
| 宝箱 | `NRun.Instance.TreasureRoom._chestButton` |
| 选 bundle | `NChooseABundleSelectionScreen` |
| 水晶球 | `NCrystalSphereScreen` |
| 确认选择 | `_selectModeConfirmButton` 或 `FindDeckConfirmButton(screen, preferPreview)` |
| 跳过 | `NChooseACardSelectionScreen._skipButton` |
| 取消/返回 | `FindDeckCancelButtons` → `previewCancel` / `closeBtn` / 任一 `NBackButton` |
| 商店 | 按槽位（`Shop(a, into)`），槽位节点是 `NMerchantSlot` 系列 |

#### 悬停提示清理（自动化最隐蔽的 flake 源）

`DismissStuckHoverTips()` 做三件事：

1. `Viewport.GuiReleaseFocus()` 释放焦点；
2. 从 `GuiGetHoveredControl()` 向上最多 4 层发 `MouseExited`，遇到 `NClickableControl` / `NCardHolder` 停；
3. 若 `NGame.Instance.HoverTipsContainer` 还有子节点，直接 `NHoverTipSet.Clear()`。

> 鼠标没动、但上一帧的 tooltip 还盖在按钮上时，`ForceClick()` 能过、真实点击会被吞。
> 我们的场景里如果出现「press 说成功但界面没反应」，先怀疑这个。

可以直接照抄的判定（等价于它的 `Clickable`）：

```csharp
static bool Clickable(Control? c) =>
    c is { } && GodotObject.IsInstanceValid(c)
             && c.IsVisibleInTree()
             && !c.IsQueuedForDeletion()
             && (c is not NClickableControl nc || nc.IsEnabled);
```

**借鉴方式（按成本排序）：**

1. **不改代码**：被测 mod 的按钮全部命名，`press` 用 id；原版屏幕（奖励、地图、休息处）用 `goto` / `console room` 跳过。
2. **加一条 `clear_hover`（最便宜、收益最高）**：bridge 里加一个命令，照抄 `DismissStuckHoverTips` 的三步。
   自动化里「点了没反应」十有八九是它。
3. **加 `press_type <Godot 类型名> [index] [--visible]`**：`FindAll<T>` + `Clickable` 过滤 + 取第 N 个 + `ForceClick()`。
   对 `NRestSiteButton`、`NConfirmButton` 这类无文本控件非常有用，且完全不依赖具体 mod。
   注意 index 的语义要固定为「过滤后的第 N 个」，否则时序一变就错位。
4. **模型身份匹配**：`Option == 某个选项对象` 这种只能写在被测 mod 自己的测试代码里，通用工具做不到。
   我们的 RelicTrade 可以在 `TEST_BUILD` 里加 `rt_pick <relicId>` 之类的命令，用遗物 id 而不是格位下标。

**不要合并整个 SpireAdvisor**：它自带 Scanner、决策模型、Python 服务端，和 sts2-mcp 的定位重叠且更重；
只取上面这套「可点判定 + 容器遍历 + 类型/身份定位 + ForceClick」的模式即可。MIT 允许借鉴代码，但要保留署名。

---

## 4. 架构

```text
┌────────────────────────────── DSH / 脚本侧 ──────────────────────────────┐
│  scenario.jsonl(plan)  →  sts2-mcp CLI / MCP  →  TCP(127.0.0.1)          │
│  断言脚本(PS)          ←  JSON 结果 / tail_log  ←                         │
└───────────────────────────────────┬──────────────────────────────────────┘
                                    │  token + JSON line
┌───────────────────────────────────▼──────────────────────────────────────┐
│ 游戏副本 #1 (1001, host)  ── Sts2Bridge ── 进程内 press / state / 截图   │
│ 游戏副本 #2 (1002, join)  ── Sts2Bridge ──                               │
│ 游戏副本 #3/#4 (1003/1004，Phase 2)                                      │
└──────────────────────────────────────────────────────────────────────────┘
```

被测 mod 不需要知道测试工具存在；它只需要：

- 给可交互节点设置稳定 `Name`；
- （可选）注册只读控制台命令输出内部状态；
- 已有 JSONL 日志（RelicTrade 已有）。

---

## 5. Phase 0：冒烟验证（先做，不过就停）

> 本机现状（2026-12-11 14:00）：`Mods\Sts2Bridge` 已存在（13:27 构建），说明 `sts2-mcp setup` 跑过一次；
> `Mods\` 里同时有 RelicTrade / RitsuLib / JmcModLib / SpireAdvisor。`sts2-mcp` 命令行工具本身是否已安装待确认。

### 5.1 安装（装进工作区，别污染用户目录）

```powershell
$env:DOTNET_CLI_HOME = 'D:\DSH Workspace\Mods\tools\dotnet-home'
& 'D:\DSH Workspace\Mods\tools\dotnet\dotnet.exe' tool install `
  --tool-path 'D:\DSH Workspace\Mods\tools\sts2-mcp' sts2-mcp
```

> `sts2-mcp setup` 会编译 bridge 并写入游戏 `Mods\` 目录，属于工作区外写入，需要一次提权（`danger-full-access`）或让用户手动执行。

### 5.2 启动两份副本

优先**让用户启动**或走 `steam://`（保证游戏是 Medium 完整性）。DSH 进程是 Low 完整性，直接 spawn 可能让游戏继承低权限，写存档/Steam 集成会出问题。

```text
SlayTheSpire2.exe --force-steam=off --clientId=1001 --fastmp=host --windowed --resolution 1280x720 --log
SlayTheSpire2.exe --force-steam=off --clientId=1002 --fastmp=join --windowed --resolution 1280x720 --log
```

（`--force-steam=off` 时 bridge 自动启用；否则要加 `--sts2-bridge`。）

### 5.3 通过判据

1. 两个窗口都进了大厅，`sts2-mcp instances` 能看到两份实例和端口。
2. `sts2-mcp call look '{}'` 返回大厅界面。
3. `press` 能选中角色、Ready、开局。
4. `goto rest site` 后两份副本都到休息处。
5. `screenshot` 能落 PNG。

任一条失败 → 先记下具体报错，再决定是「上游不兼容 0.114」还是「环境问题」。**不要在这个时候开始重写。**

---

## 6. Phase 1：RelicTrade 双人交易场景

### 6.1 被测 mod 需要的小改动（RelicTrade）

#### (a) 给可交互节点命名

`RelicTradeCode/UI/TradeUi.cs` 里所有需要被测试点到的控件设置稳定 `Name`：

| 界面 | 节点 | 建议 Name |
|---|---|---|
| Picker | 队友卡片按钮 | `rt_pick_<netId>` |
| Invite | 接受 / 拒绝 | `rt_invite_accept` / `rt_invite_decline` |
| Window | 我的遗物格 | `rt_my_relic_<index>` |
| Window | 对方遗物格 | `rt_their_relic_<index>` |
| Window | 确认 / 取消 | `rt_confirm` / `rt_cancel` |
| 休息处 | 选项按钮（游戏侧节点） | 由游戏生成，按文本 `交换` 点 |

> `press` 的 `text` 解析规则是「按钮显示文本**或节点名**」，所以命名后可以用 `{"press":"rt_my_relic_2"}`。
> 更稳的做法是先 `buttons` 拿 `id`，再 `press {"id": ...}`。

#### (b) 加一个只读控制台命令（仅 TEST_BUILD）

```csharp
#if TEST_BUILD
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;

namespace RelicTrade.Testing;

public sealed class RelicTradeStateConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => "rt_state";
    public override string Args => "";
    public override string Description => "Print RelicTrade session/locks/price.";
    public override bool IsNetworked => false;   // 只读，不要同步
    public override CmdResult Process(Player? issuingPlayer, string[] args)
        => new CmdResult(true, TradeManager.DescribeStateForTest());
}
#endif
```

在 `TradeManager` 里加对应方法，输出一行紧凑 JSON：`players(netId,gold,relics)`、`tradeCount`、`currentPrice/share`、
`hostSessions(id,a,b,phase)`、`locks`、`local(tradeId,a,b,started,myConfirmed)`。

> 注册是自动的（`ReflectionHelper.GetSubtypesInMods<AbstractConsoleCmd>()`），只要类型在 mod 程序集里且有公共无参构造。
> `DebugOnly` 默认 `true`，控制台在「有 mod 加载」时会允许调试命令。

#### (c) 日志（已有，确认字段够用）

`RelicTradeTest\run_*.log` 里现成事件：`trade_invite_send`、`trade_invite_rejected`、`trade_invite_collision`、
`trade_invite_shown`、`trade_start_received`、`trade_commit_host`、`trade_commit_received`、`trade_commit_apply_local`、
`trade_price_sync`、`trade_abort_local`、`trade_readd_option`、`rest_site_ui_refresh`。

**注意**：两个进程共用同一台机器，日志文件不同（按 NetId 分文件），断言时要按 host/client 分别读。

### 6.2 场景脚本（示意，实际字段以 bridge 的 `plan` 为准）

```json
[
  {"goto": "rest site"},
  {"clear_hover": true},
  {"press": "交换"},
  {"press": "rt_pick_1002"},
  {"wait": "invite"},
  {"clear_hover": true},
  {"press": "rt_invite_accept"},
  {"press": "rt_my_relic_0"},
  {"press": "rt_confirm"},
  {"console": "rt_state"},
  {"expect": {"me.gold": "== 25"}},
  {"screenshot": "trade_done"}
]
```

> `clear_hover` 是我们建议补的 bridge 命令（见 §3 末节），上游目前没有；没有它就先在 plan 里插入
> 一次无害的等待来顶掉 tooltip。字段名以实际 bridge 实现为准。

要点：

- 休息处选项是**每个玩家各自**的，host 和 client 要各点一次自己的「交换」。
- 队友卡片上的文本是 Steam 昵称；离线 profile 下可能是 `Player 1002`，先用 `buttons` 看清。
- 「同时邀请」场景要并发：host 点自己的「交换」后不要马上点队友，先让 client 也点「交换」，
  再让两边各自选对方——这正是手动测试最难复现、而脚本最容易做的。

### 6.3 断言规则（建议）

| 场景 | 断言 |
|---|---|
| 普通交易 | 双方 `gold` 各减 `share`；A 的遗物出现在 B、B 的出现在 A；`tradeCount` +1 |
| 价格同步 | 第二笔的 `price` = 第一笔 + `priceStep`；另一对成交时，正在交易的一对窗口数字变化（`trade_price_sync`） |
| 同时邀请 | 出现 `trade_invite_collision`；只保留一笔 `trade_commit_host`；无 `trade_abort_stale` 误杀 |
| 金币不足 | `trade_invite_rejected` reason=`NotEnoughGold`，且目标没有弹邀请 |
| 取消/超时 | `trade_abort_local` + 锁释放（后续交易仍可发起） |

建议把断言写成 PowerShell 读 JSONL，输出 PASS/FAIL 表，而不是靠看截图。

### 6.4 Phase 1 验收

- 同一条 plan 连跑 3 次，结果稳定；
- 失败时能指出是第几步、哪个副本、哪个事件缺失；
- 全程不需要人工点一下鼠标。

---

## 7. Phase 2：4 人 / 两对并发

- 追加 `--clientId=1003/1004`，`sts2-mcp` 支持 1 host + 3 joiner。
- 4 开是游戏**原生人数上限**，不需要 Limit Break。
- 重点场景：
  1. 两对同时交易，第三对完成导致价格变化；
  2. 一对成交时另一对正在选遗物（验证不关别人的窗口）；
  3. 一对超时/断线时另一对不受影响。
- 风险：4 个 Godot 实例的 CPU/内存；`--resolution 1280x720` + 关闭特效/动画加速。
- 需要 barrier 语义：`plan` 是单副本顺序执行，多副本并发要靠外部脚本同时发两条 plan（或用 `speed instant` 降时序不确定性）。

---

## 8. Phase 3：通用化（可选，别提前做）

只有当**第二个 mod** 需要同一套测试时再做：

- 把选择器（节点名/文本）外置成 JSON，随被测 mod 走；
- 场景库目录化：`scenarios/<mod>/<case>.jsonl`；
- 断言库：把 JSONL 事件断言抽成函数；
- 文档化「如何接入一个新 mod」（命名规范 + 控制台命令 + 日志事件）。

---

## 9. 目录与产物约定

```text
D:\DSH Workspace\Mods\
├─ tools\                   # dotnet / ilspy / godot / nuget 等开发工具
└─ src\TestPilot\           # 本项目：驱动 + 脚本 + 文档
   ├─ plans\*.json
   ├─ assert\*.ps1
   ├─ out\                  # 运行产物：截图、JSON 结果、日志副本（不提交）
   ├─ tool\sts2-mcp\        # sts2-mcp CLI（运行时驱动，含 bridge-src）
   ├─ cache\                # bridge 编译缓存
   └─ docs\                 # handoff.md（本文件）+ development.md
```

- 不进 `dist\`，不进测试包，不进游戏 mods（bridge 由 `sts2-mcp` 自己管）。
- `out\` 可以随时删。

---

## 10. 风险与回退

| 风险 | 触发条件 | 应对 |
|---|---|---|
| 0.114 运行期不兼容 | `setup` 编译通过但 `look`/`press` 报错 | 用 `sts2-inspect` 对比成员名，做最小补丁（1–3 处） |
| 上游停更 | 仓库 0 star、最后提交 2026-10-16 | fork 自维护（见 §11），补丁保持最小 |
| 4 人未验证 | 3/4 号副本进不去大厅 | 先用 2 人跑通，4 人降级为「两两配对 + 同一 run 重复」 |
| 节点名不稳定 | 游戏或 mod 改 UI | 全部走 `Name` 常量，集中定义 |
| 悬停提示挡住点击 | 鼠标停在残留 tooltip 上 | 点击前先 dismiss tooltip（SpireAdvisor 的 `DismissStuckHoverTips` 思路），或 `force` 点击 |
| 低权限启动游戏 | 从 DSH 直接 spawn | 让用户启动，或用 `steam://rungameid/2868840` |
| 文件队列写不进 `%APPDATA%` | DSH 沙箱 | 优先用 TCP；写队列时申请提权 |

**回退方案**（仅当 bridge 完全跑不起来）：按最少能力自建 300 行 bridge（`press` / `state` / `wait_for` / 文件队列），
不要顺手重写整套。

---

## 11. 许可证与上游协作策略

- 上游是 **MIT**：可以 fork、修改、闭源或开源分发，**义务是保留版权声明与许可证文本**。
- 不需要作者同意就能发布你自己的版本；但**不要**用同名 NuGet id（`sts2-mcp`）发布，避免冲突。
- 建议顺序：
  1. **先 fork 并保持 `upstream` remote**，把 0.114 兼容改成**最小 patch set**（一个 commit 一件事），在 `PATCHES.md` 里记录；
  2. 给上游发 PR（兼容修复 + 可选：我们写的 RelicTrade 示例 plan）；
  3. 上游两周无响应或明确停更 → 发布自己的维护版，命名带后缀（如 `sts2-mcp-0114` 或 `yourname/sts2-mcp`），README 首行注明 fork 来源与差异；
  4. 如果只在本机用，**不发布**是最省事的（本地 vendored 源码 + 脚本）。
- 提醒：仓库建于 2026-10-15、最后提交 10-16、0 star/0 fork/0 issue，属于**单人早期项目**，随时可能重构。
  因此我们的补丁要**贴边**（新增文件 > 改老文件），不要大改内部结构。

---

## 12. 完成标准（DoD）

- [ ] Phase 0 五项全过，并在文档里记录 `sts2-mcp` 版本 + 游戏版本 + bridge 编译结果
- [ ] RelicTrade 只读命令 `rt_state` 可用，输出稳定 JSON
- [ ] RelicTrade UI 节点全部有稳定 `Name`
- [ ] 双人普通交易 plan 可重复跑通（3 次）
- [ ] 同时邀请 / 价格同步 两个场景有自动断言
- [ ] 失败时输出「第几步 + 哪个副本 + 缺哪个事件」
- [ ] 4 人场景至少跑通一次两对并发（结果记录在案）
- [ ] `tools/test-pilot/` 下有一页 README 说明怎么跑
- [ ] 正式包 `dist\RelicTradeTest-v0.1.0.zip` 不含任何测试工具代码

---

## 13. 参考资料

- sts2-mcp 仓库：<https://github.com/MrNice/sts2-modding-kit>
- bridge 说明：<https://github.com/MrNice/sts2-modding-kit/blob/main/bridge/README.md>
- 联机测试 skill：<https://github.com/MrNice/sts2-modding-kit/blob/main/skills/sts2-coop-testing/SKILL.md>
- NuGet：<https://www.nuget.org/packages/sts2-mcp>
- 官方模板的多开/调试 wiki：<https://github.com/Alchyr/ModTemplate-StS2/wiki/Testing-and-Debugging>
- SpireAdvisor（操作层参考，MIT）：<https://github.com/YuuLuo/spire-advisor>
- 无头战斗测试（互补）：<https://www.nuget.org/packages/TestTheSpire>
- KitLib（重型替代，含 MCP 服务器）：<https://github.com/WRXinYue/STS2-KitLib>
- RelicTrade 交接文档：`src\RelicTrade\docs\development\handoff.md`

---

## 14. 给新会话的开场提示词（可直接粘贴）

> 读 `D:\DSH Workspace\Mods\src\TestPilot\docs\handoff.md`，按里面的 Phase 0 开始做。
> 游戏是 0.114.0，工具是 `sts2-mcp`（MIT，仓库 MrNice/sts2-modding-kit）。
> 第一步只做冒烟：装 tool、起两份离线副本（`--force-steam=off --clientId=1001/1002 --fastmp=host/join`）、
> 确认 `instances` / `look` / `press` / `goto rest site` / `screenshot` 都工作。
> 不要重写 bridge；不要改游戏本体；不要碰 profile1 存档。
> 冒烟结果先报告，再进入 Phase 1。
