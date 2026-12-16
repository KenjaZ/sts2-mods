# TestPilot 开发技术文档

> 本文是 TestPilot 自己的开发/技术文档，随功能变更持续更新。
> 交接背景与阶段计划见同目录 `handoff.md`（只作历史参考，不再改它）。
> 最后更新：2026-12-11

## 1. 定位与边界

TestPilot 是 DSH 驱动《杀戮尖塔 2》mod 测试的**眼睛和手**：

- **眼**：读游戏状态（玩家/金币/遗物/手牌/敌人/界面按钮/事件）。
- **手**：进程内点击游戏控件（不依赖 OS 输入）。

边界：

- **不做** AI 决策/自动爬塔（那是 SpireAdvisor 的事）。
- **视觉/模拟点击只用于「一局游戏内」测试 mod 功能实例**；房间跳转、给资源、起局、改 mod 开关等
  优先走游戏控制台命令 / 配置文件 / 模型 API，不要舍近求远。
- 不改游戏本体、不碰真实存档（`%APPDATA%\SlayTheSpire2\steam\`），只用测试档案
  `%APPDATA%\SlayTheSpire2\default\<clientId>\`。

## 2. 组件与位置

```text
D:\DSH Workspace\Mods\
├─ src\TestPilot\
│  ├─ _env.ps1            环境变量 + Invoke-Sts2 / Start-TestCopy / Set-ModEnabled
│  ├─ plans\              场景脚本（plan JSON）
│  ├─ assert\             断言脚本（待建）
│  ├─ out\                运行产物（截图/结果，可删）
│  ├─ tool\sts2-mcp\      sts2-mcp CLI（运行时驱动；含 bridge-src 源码）
│  ├─ cache\              bridge 编译缓存（setup 生成）
│  └─ docs\               development.md（本文档）+ handoff.md（历史交接）
├─ src\RelicTrade\        被测 mod（不属本工具）
└─ tools\                 dotnet / ilspy / godot / nuget 等开发工具
```

游戏侧唯一运行组件：`<游戏目录>\Mods\Sts2Bridge\`（由 `sts2-mcp setup` 编译、
从 `cache\bridge\<hash>\out\` 复制安装）。注意：DSH 当前是 workspace-write 策略，
**复制到游戏目录需要一次提权**（danger-full-access）；编译本身在工作区内完成。

## 3. 运行时链路

```text
PowerShell 脚本 ──> sts2-mcp CLI ──TCP(127.0.0.1:<port>)──> Sts2Bridge（游戏进程内）
        │                   │                                   │
        │                   └─ 读 %APPDATA%\SlayTheSpire2\bridge\instances\<pid>.json 拿 port+token
        └─ Start-TestCopy 启动游戏副本 --force-steam=off --clientId=100X --fastmp=host/join
```

要点：

- 游戏副本必须由**工作区外**的进程启动（工作区内 exe 会被 DSH 降为 Low 完整性，写不了游戏目录/档案）；
  `Start-Process` 启动 `<游戏目录>\SlayTheSpire2.exe` 是 Medium，正常。
- CLI 在工作区内跑没问题：它只读实例 JSON + 连 TCP。
- `sts2-mcp launch` 不用（它会复制 mod、改档案、写游戏目录，属于重手段）。

## 4. 游戏侧点击机制（v0.114/0.115，反编译核实）

### 4.1 NClickableControl 事件链

```text
真实鼠标: _GuiInput(InputEventMouseButton)
  ├─ 按下: EmitSignal(MousePressed, event)   → 连到 HandleMousePress → OnPressHandler() → OnPress()
  └─ 松开: EmitSignal(MouseReleased, event)  → 连到 HandleMouseRelease → OnReleaseHandler() → OnRelease() + EmitSignal(Released)
```

- `OnPressHandler/OnReleaseHandler` 是**非虚**方法，内部调虚方法 `OnPress/OnRelease`；
  子类通过 override `OnPress/OnRelease` 或监听信号实现自己的逻辑。
- `ForceClick()`（NClickableControl 公开方法，文档注明 "Used by AutoSlay"）只做
  `OnRelease() + EmitSignal(Released)`，**不发 MousePressed/MouseReleased**。
- `DebugPress()/DebugRelease()`（公开方法）分别发 `MousePressed` / `MouseReleased` 信号
  （带合成的左键 InputEventMouseButton）。

### 4.2 为什么 bridge 原来的 press 点不动卡片/商品

- 卡片持有者 `NCardHolder.ConnectSignals()` 监听的是 **hitbox 的 MousePressed/MouseReleased 信号**，
  然后 `EmitPressed()/EmitAltPressed()`（`Pressed` 信号）交给容器（奖励/选牌/升级/商店）处理。
- 商店槽位同理：监听 hitbox 的鼠标信号，而不是 `OnRelease`。
- bridge 旧实现直接反射调 `OnPressHandler/OnReleaseHandler`，**绕过了 MousePressed/MouseReleased 信号**，
  于是 `press` 返回成功但界面无反应（SpireAdvisor 用的是信号/ForceClick/`EmitSignal(Pressed)`）。

结论：正确的“点击”= `GrabFocus()` + `DebugPress()` + `DebugRelease()`（发出鼠标信号），
这对普通按钮和卡片/槽位都成立；确实需要“按下即触发”的控件靠 GrabFocus 的聚焦事件。

### 4.3 SpireAdvisor 操作层可借鉴点（MIT，参考不合并）

- 定位：不用文本，用**模型身份**（`NMapPoint.Point == 目标`、`NRestSiteButton.Option == 选项`、
  `NMerchantSlot.Entry == 条目`、`NCardHolder.CardModel == 卡`）。
- 抗干扰：`DismissStuckHoverTips()`（释放焦点 + 向上 4 层发 MouseExited + 清 HoverTips），
  解决“鼠标没动但 tooltip 吞点击”的 flake。
- 备用入口：`holder.EmitSignal(Pressed)`、`cardGrid.EmitSignal(HolderPressed, holder)`、
  `_skipButton.ForceClick()`、`FindAll<NBackButton>`。

## 5. 本体配置与路径（官方文档核实）

| 文件/路径 | 作用 |
|---|---|
| `%APPDATA%\SlayTheSpire2\default\<clientId>\settings.save` | 测试档案：显示、mod 列表（`mod_settings.mod_list[].is_enabled`）、语言 |
| `%APPDATA%\SlayTheSpire2\steam\<steamid>\` | 真实 Steam 存档（**不要碰**） |
| `%APPDATA%\SlayTheSpire2\mods\config\*.json` | 各 mod 的配置（JmcModLib 等） |
| `%APPDATA%\SlayTheSpire2\bridge\instances\<pid>.json` | bridge 发现文件：`port`/`token`/`clientId`/`fastMp` |
| `%APPDATA%\SlayTheSpire2\logs\godot.log` | 最近一次运行日志（`logs` 目录保留历史） |
| `<游戏目录>\Mods\<Id>\<Id>.json` | mod 清单（`id`/`dependencies`/`min_game_version`） |
| `<游戏目录>\steam_appid.txt` | 免 Steam UI 启动（内容 `2868840`） |

官方文档要点（Alchyr/ModTemplate-StS2 wiki）：

- 开发者控制台：`~` / `` ` `` / `*` / `'` / `Shift+8`；`help` / `help <cmd>`。
- 本地联机：host `-fastmp host_standard`，client `-fastmp join`，第 3/4 人加 `-clientId 1001/1002`。
- 日志：`%APPDATA%\SlayTheSpire2\logs`，`godot.log` 为最新。
- mod 开关：主菜单 → 设置 → 游戏设置 → Modding（模组设置），勾选状态在 `settings.save.mod_list`，
  **正常退出时落盘**；运行中改文件会被覆盖。

## 6. 现有能力清单

| 能力 | 入口 | 状态 |
|---|---|---|
| 启动/停止副本 | `Start-TestCopy` / `Stop-TestCopies` | 可用 |
| 读界面/按钮/状态 | `call look/state/screen/buttons/tree/node` | 可用 |
| 读界面文字（含坐标/提示） | `call texts {"max":N}` | 可用（0.115 验证：主菜单、商店价格/卡牌、tooltip） |
| 登记可测目标 | `call register` 或 mod 调 `TestPilot.Api.Register` | 可用 |
| 读取已登记目标 | `call targets` | 可用（id/kind/data/rect/visible/enabled） |
| 清理悬停提示 | `call clear_hover` | 可用 |
| 行动后变化 | `press` 返回 `screen` + `added`/`removed` | 可用 |
| 点击前校验文字 | `press {"id":..., "expectText":"交换"}` | 可用（不符直接报错，避免点错重建后的节点） |
| 界面分类 | `call classify` | 可用（screen/kind/known/actions/needSelect） |
| 兜底处理 | `call fallback {"pick":N}` | 可用（仅原版白名单：skip > cancel > confirm；必须选择时选前 N） |
| 战斗读状态 | `call state` / `call look` | 手牌含 `id/text/values/playable/why/target/cost`；己方+队友 `hp/maxHp/block/powers`（含公开数值/布尔属性）；药水 `index/id/name`；敌人意图含 `damage/hits` 与数值属性；`combat.playersTakingExtraTurn` 为额外回合玩家 netId；`state.modStates` 放各 mod 注册的状态 |
| 查询注册状态 | `call query {"what":"states"}` | 返回通过 `TestPilot.Api.RegisterState` 注册的 JSON（同 `state.modStates`） |
| 战斗等待 | `call wait_for {"kind":"my_turn","timeoutSeconds":20}` | 可用（my_turn / turn_ended / combat_over / room / screen / idle） |
| 药水 | `call potion {"action":"use","index":0,"target":0}` / `{"action":"discard",...}` | 可用（AnyEnemy 要目标；AnyAlly/AnyPlayer 默认自己；非指向性忽略目标；mod 放宽目标时可用 `ally`） |
| 加状态（buff） | `call power {"id":"STRENGTH","amount":100,"target":0}` | 可用（走游戏网络化 `console power`，自动补 `_POWER`；target 为 `Creatures` 索引，玩家在前、敌人在后） |
| 本地化导出 | `call locdump {"tables":"cards,relics,potions,powers,monsters,static_hover_tips,enchantments,afflictions,characters,events,ancients,acts,epochs"}` | 可用（当前语言 + 英文，自动恢复语言；结构 `tables[table][lang][key]`，供 WikiIndex 建索引） |
| 模型元数据导出 | `call modelinfo` | 可用（角色/颜色/初始数值、事件、Epoch、卡牌归属/稀有度/类型/费用/辉星/升级文本/关键词、遗物/药水稀有度、附魔/侵蚀名称描述；中英双语） |
| 美术资源导出 | `call assetdump {"outDir":"...","kinds":"card,relic,potion,character,monster,epoch,ancientmap,runhistory,ancientbg","maxWidth":512}` | 可用（卡图/遗物/药水图标/角色图/怪物图/Epoch 图/先古地图图标/运行记录头像/先古背景 PNG + manifest；按 kind 分批调用会合并 manifest） |
| 取消指向/弹窗 | `call cancel {"times":1}` | 可用（发 `ui_cancel`，清掉残留的指向箭头/弹窗） |
| 出牌预览（指向目标时的卡面数值） | `call preview_card {"handIndex":2,"ally":1}` | 可用（克隆 `DynamicVars` 走 `UpdateCardPreview` 补丁链，不真实出牌、不污染手牌） |
| 渲染层卡面预览 | `call aim_card {"handIndex":2,"ally":1}` | 可用（`NCard.SetPreviewTarget` → 读渲染文本；不移动鼠标，读完自动还原） |
| 通用战斗冒烟 | `scenarios\combat-smoke.ps1` | 可用（起战斗→用药水→出牌→结束回合→胜利→跳奖励；内部用 godmode 保活） |
| 断言库 | dot-source `assert\TestPilotAssert.ps1` | 可用（`Tp-Get`/`Tp-PowerAmount`/`Expect-*`/`Wait-TpUntil`/快照 diff/汇总报告；离线自检 `assert\self-test.ps1`） |
| 点击控件 | `call press` | 可用（v0.114/0.115 已验证：事件选项、休息处、前进、返回、主菜单/暂停/设置、顶栏） |
| 卡片点击（选牌/升级/奖励） | `call press <…/Hitbox>` | 可用：发 `NCardGrid.HolderPressed`（0.115 验证：锻造升级 痛击→痛击+） |
| 商店槽位购买 | `call press <…/Hitbox>` | 可用：先 `MouseEntered` 再 `DebugPress/DebugRelease`（0.115 验证：302 金买遗物） |
| 场景计划 | `plan <file>` | 可用（press/console/wait/speed/screenshot） |
| 控制台 | `call console` | 可用（room/gold/event/fight/act…） |
| 截图 | `call screenshot` | 可用（base64 → out\*.png） |
| mod 开关 | `Set-ModEnabled` / `Get-ModEnabled` | 可用（写 `mod_list`，需该副本关闭） |
| 多开 | 1001/1002… | 2 开已验证；4 开待 Phase 2 |

## 7. 已知问题与下一步

| 问题 | 状态/计划 |
|---|---|
| `press` 对 `NCardHolderHitbox` / 商店槽无效 | **已修复**：卡片走 `NCardGrid.HolderPressed`；商店槽先 `MouseEntered` 再发鼠标信号；0.115 实测通过 |
| 悬停 tooltip 吞点击 | **已加 `clear_hover`**（释放焦点 + 向上发 MouseExited） |
| 无类型定位 | 计划加 `press_type <Godot 类型> [index]`（FindAll+Clickable+第 N 个） |
| bridge 补丁会随工具升级丢失 | 补丁在 `tool\sts2-mcp\.store\...\bridge-src`；升级 sts2-mcp 后需重打（见 §10） |
| 被测 mod 的控件没有稳定名字/文本 | 用 `Api.Register` 登记（见 §8）；或在 mod 里加稳定 `Name` |
| 战斗操作 | 暂缓（用户指定） |
| 兜底 `select_first_n` 未实测 | 已实现（解析提示里的 N，选前 N 张后确认），但还没有“必须选择且无取消”的界面实测 |
| 0.115 附魔选牌屏 `NDeckEnchantSelectScreen` 漏白名单 | **已修复**：加入 `card_select`，并加启发式（原版程序集 + `*SelectScreen` + Card/Deck/Enchant）覆盖同类屏 |
| `texts` 在 ScrollContainer 里坐标可能是负偏移（商店） | 只按相对顺序用，别当屏幕绝对坐标 |

CLI 提醒：`call <cmd> [json] [player]` 只传 player 时要补 `{}`（如 `call screen '{}' client`）；
内联 JSON 含空格会被 PowerShell 拆参数，复杂内容用 plan 文件，或用 `_bridge.ps1` 的 `Invoke-Bridge`（保留引号）。
`press` 对 disabled 控件默认返回 NotYet（plan 会重试到超时）；**不要用 `force` 绕过**，否则按钮可能静默无效。

**bridge 生命周期（不常驻）**：TestPilot 是本地测试工具，不是常驻游戏 mod。
`Start-TestCopy` 把最新 bridge 构建复制到 `<游戏>\Mods\Sts2Bridge` 并在测试档案里启用；
`Stop-TestCopies` 停止后删除该目录。正常游玩时 `Mods` 里没有 TestPilot，也不会出现在模组管理里。
其他 mod 的测试构建引用 `Sts2Bridge.dll`，正常游玩请用 release 构建。

## 8. 对外 API（v1 设计，供被测 mod 调用）

**方式**：被测 mod 直接引用 `Sts2Bridge.dll`，调用静态类（测试会话里 bridge 必然已加载）。

```csharp
using TestPilot;

// 1) 建 UI 时登记一个可测元素（几行）
var cell = new Button { ... };
cell.Pressed += () => TradeManager.ChooseRelic(i);
TestPilot.Api.Register(
    node: cell,
    id: $"rt_my_relic_{i}",
    kind: "relic_slot",
    dataJson: $$"""{"relic":"{{relic.Id.Entry}}","index":{{i}}}""");

// 2) 登记整 mod 的只读状态（返回一行 JSON）
TestPilot.Api.RegisterState("RelicTrade", () => TradeManager.DescribeStateForTest());

// 3) 兜底（无路可走时才用）：原版界面 跳过 > 取消 > 确认；必须选择时选前 N 张
string info = TestPilot.Api.Classify();   // 先问：这界面是什么、能做什么
string done = TestPilot.Api.Fallback();   // 再让工具兜底
```

**兜底约束**：只处理原版白名单界面（奖励 / 选牌附魔 / 蜡质遗物 / FTUE / 宝箱 / 普通确认）；
mod 自己的界面不碰。每次返回 `{screen, kind, did, picked/confirmed/note}`，调用方应记成 **warning**
（说明被测 mod 没处理这个界面），不要静默通过。

**bridge 侧命令**：

| 命令 | 用途 |
|---|---|
| `targets` | 列出已登记目标：id / kind / data / rect / visible / enabled |
| `press` | 优先按 id 找登记目标点击；找不到再按节点路径；可选 `expectText` 校验 |
| `classify` | 当前界面：kind / known / actions / needSelect |
| `fallback` | 原版白名单兜底：skip > cancel > confirm > 选前 N；返回做了什么 |
| `query {"what": ...}` | `screen` / `targets` / `texts` / `states`，回 JSON（给其他 mod / 脚本） |

**约定**：id 全局唯一且稳定；同 id 重复登记覆盖；节点释放后自动剔除；`kind` 由 mod 自定义（工具不解释）；`data` 是 JSON 字符串。

**为什么这样设计**：图标按钮没有文字，黑盒只能靠 tooltip/顺序猜；登记后 id + data 就是“稳定的名字”，测试期 UI 元素不变时最可靠。

## 9. 路线图（顺序）

1. 黑盒眼睛：`texts` ✅、`clear_hover` ✅、行动后 diff ✅、`expectText` ✅、`classify`/`fallback` ✅（`select_first_n` 待实测）；
   `press_type` 待做。
2. 协作口：✅ `Api.Register / RegisterState / Query` + `targets` + `press` 优先按登记 id。
3. 战斗：C0 冒烟 ✅（出牌/结束回合/格挡/胜利→奖励）；C1 眼睛 v2 ✅（卡面文字+数值、可出原因、己方/队友血量格挡状态、
   药水、意图数值、`wait_for`）；C2 手 ✅（`potion` 使用/丢弃、目标规则、`play_card` 目标校验与失败原因）；
   C3 通用冒烟 ✅（`scenarios\combat-smoke.ps1`）；C4 多人战斗待做。
4. 工程化：把 bridge 源码收进 `src\TestPilot\bridge-src`，用脚本在 `setup` 前覆盖；部署到游戏目录用一次提权命令（待做）。
5. 按需：第二个 mod 接入时再评估是否要扩展选择器/状态接口。

> 具体某个被测 mod 的测试场景与断言归它自己的文档，不写在这里。

## 10. 变更记录

> 只记能力变化；具体验证细节见对应章节与 `out\` 归档。

- 2026-12-11 建立文档；bridge 点击链路（普通控件 / 卡牌 / 商店）在 v0.115 验证。
- 2026-12-11 眼睛与协作口：`texts` / `targets` / `register` / `clear_hover` / `expectText`，`Api.Register / RegisterState / Query`。
- 2026-12-11 兜底：`classify` / `fallback`（仅原版白名单，skip > cancel > confirm > 选前 N）。
- 2026-12-12 战斗 C0–C3：手牌文字/数值/可出原因、队友血量格挡状态、药水、意图、`wait_for`、`potion`、`cancel`；
  `preview_card`（数值预览）与 `aim_card`（渲染卡面预览）；通用冒烟 `scenarios\combat-smoke.ps1`。
- 2026-12-12 0.115 附魔选牌屏加入白名单（原版 `*SelectScreen` 启发式），同类屏不再漏。
- 2026-12-12 bridge 改为不常驻：`Start-TestCopy` 安装、`Stop-TestCopies` 移除；安装时检测游戏进程，避免覆盖被占用文件。
- 2026-12-12 协作数据：`state.modStates` + `query` 读 `RegisterState`；`powers` 输出公开数值/布尔属性；新增 `power` 命令（网络同步加 buff，自动补 `_POWER`）；`state.combat.playersTakingExtraTurn` 暴露额外回合玩家。
- 2026-12-12 测试归档按项目分目录、只增不删；工作区《必读须知》加入 §10 TestPilot 声明。
- 2026-12-13 断言库 Phase 1：`assert\TestPilotAssert.ps1`（读取/断言/等待/快照 diff/汇总报告），
  `assert\self-test.ps1` 离线自检；报告写 `summary.json` + `summary.md`。PowerShell 5.1 下含中文的脚本需存 UTF-8 BOM。
- 2026-12-13 断言库 Phase 2：`Tp-Card` / `Tp-Hand` / `Tp-Enemy` / `Tp-Preview` / `Tp-RenderedText`（渲染卡面），
  `Expect-Match` / `Expect-PowerAmount` / `Expect-NoPower` / `Expect-RenderedContains`；自检覆盖离线部分。
- 2026-12-13 新增 bridge `locdump`：导出本地化表（当前语言 + 英文，`StartOverridingLanguageAsEnglish` 后自动恢复），
  供 WikiIndex 建“中文 → 代码 ID”索引；v0.115.0 实测导出 888.9 KB，建库 1651 实体 / 8517 词条。
- 2026-12-13 `locdump` 扩展 `enchantments` / `afflictions`（附魔 57 key、侵蚀 22 key）；
  新增 `modelinfo`：角色（ID/中英名/代表色/顺序）、卡牌（归属角色、稀有度、类型、费用、升级费用与描述、关键词）、
  遗物/药水稀有度、附魔/侵蚀中英名与描述。v0.115.0 实测 6 角色 / 718 卡 / 316 遗物 / 69 药水 / 24 附魔 / 10 侵蚀，622 KB。
- 2026-12-13 新增 `assetdump`：运行时导出卡图（不带卡框，512 宽）、遗物/药水图标（RGBA）、角色图（角色选择图标）
  到 `outDir`，并写 `manifest.json`；支持按 kind 分批导出并合并清单。v0.115.0 实测 1109 张图 / 129.7 MB，missing=0。
  `locdump` 补 `characters` 表；`modelinfo` 角色补 `startingHp/startingGold/maxEnergy`。
  已知限制：角色侧只有 `char_select_*` 图标（132×196，带背景），真正立绘是场景/Spine，未做离屏渲染。
- 2026-12-13 `modelinfo` 卡牌补第二资源 `starCost` / `upgradedStarCost`（辉星；无该资源为 `null`，X 费为 `"X"`）；
  v0.115.0 实测 23 张储君卡带星费（ALIGNMENT 2、COMET 5、DECISIONS_DECISIONS 6…），其余为 null。
- 2026-12-13 `assetdump` 新增 `monster`：用 SubViewport 离屏渲染 `MonsterModel.CreateVisuals()` 为透明 PNG（512×512）；
  v0.115.0 实测 107 个怪物图，全量资源 1217 文件 / 138.3 MB，manifest `counts` 含 `monster`。
- 2026-12-14 事件数据：`locdump` 增加 `events` / `ancients` / `acts` 三张表（832 / 465 / 6 key）；
  `modelinfo` 增加 `events[]`：`{id, isAncient, act, actIndex}`（act 为 ActModel ID，如 OVERGROWTH/HIVE；
  actIndex 为 0/1/2，共享事件为 null/-1）。v0.115.0 实测 70 个事件、其中 8 个先古之民。
- 2026-12-14 Epoch 与先古地图：`locdump` 增加 `epochs` 表（297 key）；`modelinfo` 增加 `epochs[]`
  （66 个：id / title / description / unlockText 中英 / chapterIndex / era / eraPosition / state / unlocked / revealed，
  状态来自 `SaveManager.Instance.Progress.Epochs`）；`assetdump` 增加 `epoch`（66 张 RGBA）与
  `ancientmap`（8 个图标 + 8 个 outline，RGBA），manifest counts 合并。
- 2026-12-14 先古之民素材：`assetdump` 增加 `runhistory`（8 头像 + 8 outline，88×88 RGBA）与
  `ancientbg`（优先导出游戏自带的完整原画 `res://images/ancients/<id>_placeholder.png`：DARV/NONUPEIPE/OROBAS/PAEL/TANX/VAKUU，
  1024×480；NEOW/TEZCATARA 无整图，改用背景场景离屏渲染 1024×576；VAKUU 另导出 `_placeholder` / `_angry` 两张 1024×480）。
  `kinds` 支持逗号字符串（PowerShell 下数组 JSON 会被拆坏，推荐字符串）。全量资源 1305 文件 / 158 MB。
- 2026-12-14 单人测试环境：新增 `scripts\singleplayer.ps1` 与 `docs\singleplayer-setup.md`；
  `prepare` 拷全解锁存档、清 `current_run*`、`fullscreen=false`；`start` 离线窗口化启动；
  `run` 自动走 单人模式→标准模式→角色选择→确认；`status`/`prepare` 已实测，`run` 待首次实机。
