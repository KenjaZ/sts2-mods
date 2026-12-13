# 杀戮尖塔 2 Mod 开发技术心得 / Lessons & Standards

这份文档记录本项目实际踩过的坑，以及交接后应遵守的技术规范。

## 1. 游戏/引擎环境

### .NET SDK 与 Godot 运行时不是一回事

- 项目用 .NET 9 SDK 编译。
- Godot 4.5.1 Mono 启动 C# 时要求 **.NET 8 runtime**。
- 本机系统只有 .NET 6，工作区只有 .NET 9，所以直接 `godot --export-pack` 会报：

```text
Framework: 'Microsoft.NETCore.App', version '8.0.0'
Failed to load compatible .NET runtime
```

解决：给 Godot 进程设置：

```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
$env:DOTNET_ROOT = 'D:\DSH Workspace\Mods\tools\dotnet'
```

不要用游戏自带的运行环境去猜；构建和 pck 导出是两个步骤。

### 构建脚本不等于测试构建

`scripts/build.ps1` 默认不传 `TestBuild=true`，需要显式 `-TestBuild`。  
`TEST_BUILD` 没定义时：
- `TestCheats.cs` 被裁掉；
- `RestSiteTestLog` 的条件方法变成空；
- 日志/热键消失，但 DLL 仍然能加载。

测试包必须显式：

```text
-p:TestBuild=true
```

### 游戏路径必须封闭

本机：

```text
D:\Game\Steam\steamapps\common\Slay the Spire 2
```

工作区：

```text
D:\DSH Workspace\Mods
```

不要因为一次构建通过就把路径硬编码到新的脚本里；安装包脚本已经支持 Steam 注册表和常见库路径。

## 2. Godot UI

### 不要在信号回调里 Free 节点

错误做法：

```csharp
button.Pressed += () => { root.Free(); };
```

会触发：

```text
Object '<...>' was freed or unreferenced while a signal is being emitted from it.
```

正确做法：

```csharp
root.Hide();
root.QueueFree();
```

清内容：

```csharp
_root.RemoveChild(child);
child.QueueFree();
```

### 根节点复用，不要每次 Build 都新建

早期 `EnsureRoot()` 每次 `CloseRoot()` 再创建新 root，旧节点 QueueFree 前还在渲染，造成：
- 双层弹窗；
- 旧按钮挡住新按钮；
- 信号回调销毁自身。

现在：
- 只创建一个 `_root`；
- `Build` 复用 root，只清内容；
- `CloseAll` 隐藏并 QueueFree。

### 双层面板的根因通常是重复构建

`Build` 已经创建了面板，lambda 内部又调用 `MakePanel`，就会得到两层 9-patch。  
排查 UI 重叠先看：
- 是否有两个 `MakePanel`；
- 是否 `Build` 里又创建根；
- 是否旧 root 尚未释放。

### 9-patch / 资源路径

- 运行时路径必须是 `res://images/ui/...`。
- `docs/art/README.md` 里历史写法 `res://RelicTrade/images/...` 是旧路径；以本文件和 `TradeUi.cs` 为准。
- 只改 DLL 不会更新 PNG/本地化；必须重新导出 pck。
- 面板 9-patch margin 48，按钮 StyleBoxTexture margin 24。

## 3. 本地化

### 绝不能放同名表

pck 中如果出现：

```text
localization/zhs/settings_ui.json
localization/zhs/rest_site_ui.json
```

会覆盖原版同名表，导致设置/休息处菜单显示 `TRADE_...` 原始 key。

本项目所有文案只在：

```text
localization/zhs/trade_ui.json
localization/eng/trade_ui.json
```

休息处标题通过 `IModRestSiteOptionCustomTitle` 从 `trade_ui` 读取。

### 文案要审计

- 143 条里只有约 36 条当前实际接线；
- 错误/Toast/队友状态文案是 reserved，不是全部显示；
- 新增 key 要同时改 zhs/eng；
- 导出前跑 `scripts/verify-localization.ps1`。

### 玩家昵称不是 NetId

`Player.NetId` 是网络 ID，不是 Steam 昵称。  
游戏本体用：

```csharp
PlatformUtil.GetPlayerNameRaw(NetId.Platform, netId)
```

- 显示在普通 `Label`/`Button` 用 `GetPlayerNameRaw`；
- BBCode/RichTextLabel 才用 `GetPlayerName`（会转义标签）；
- 取不到时回退 `Player <NetId>`。

## 4. 联机与状态同步

### RelicCmd/PlayerCmd 只改本地

`RelicCmd.Remove/Obtain`、`PlayerCmd.LoseGold` 不会自己跨端复制。  
主机执行后，客机必须在本地执行同一份 commit，否则：
- 主机看到 A 有遗物，客机看到 A 没有；
- 交易选项/金币不同步；
- 后续校验误判。

### 主机校验要在邀请前

`HostInviteAsync` 的顺序：

```text
玩家存在 → duplicate → locks → gold → relic → action
```

不要在邀请已经弹出后才校验金币/行动；否则目标看到接受界面，点接受才失败。

### 金币不足不是“通讯失败”

本项目的真实案例：

```text
trade_invite_send
trade_abort_local reason=PartnerNotEnoughGold
```

Sidecar 消息其实到了 host；host 在校验阶段直接拒绝，所以目标收不到 invite。  
排查必须先看 `trade_invite_rejected` 的 `reason/aGold/bGold/share`，不要先怀疑网络。

### 双方同时邀请

- 不能简单 `Busy` 掉第二笔；第二笔的 abort 会 `CloseAll`，把第一笔 accept 一起关掉。
- 规则：先到 host 的第一笔获胜。
- 只 abort 后到方的 outgoing session，然后**重新发第一笔 invite**，确保它重新显示。
- 客机 abort 必须按 `TradeId` 过滤，旧 abort 不能关新 session。
- `JoinAsTargetAsync` 如果本地还有 outgoing session，要：
  - 完成旧 TCS（false）；
  - 创建新的 `IsInitiator=false` session；
  - 不能复用旧 `IsInitiator=true`，否则“自己/对方”会反。

### TCS 与休息处 OnSelect

`RelicTradeOption.OnSelect` 返回的 Task 结束，休息处才继续清理。  
任何 abort/timeout/commit 路径都必须：
- `CompleteLocal(true/false)`；
- `CompleteRemoteWaiters`；
- 释放 `HostSessions` / `PlayerLocks`。

`ResetForRun` 清空集合前要完成旧 TCS，否则旧协程永久挂起。

### 休息处 UI 刷新是异步竞态

日志出现：

```text
success True
Clearing all remaining rest site options...
Completing rest site...
RestSiteOptionHoveredMessage IndexOutOfRange
```

说明数据已清空，UI 按钮还在。  
`CompleteLocal` 的 TCS continuation 与 `RestSiteSynchronizer` 清理不是同一时刻；只刷新一帧会过早。

当前修复：下一帧 + 0.25s + 0.75s 调用 `NRestSiteRoom.UpdateRestSiteOptions`。  
如果仍残留，检查：
- refresh 方法是否被反射找到；
- `NRestSiteRoom.Instance` 是否已销毁；
- 是否有其他 mod 重建了休息处 UI。

### 拾取效果不能阻塞 Commit

玩具盒/木札的 `AfterObtained` 会：

```text
RewardsCmd.OfferCustom
→ 弹出奖励选择
→ await 玩家操作
```

如果交易流程 await 它：
- 交易窗挡住奖励 UI；
- Commit 永远不广播；
- 60 秒后超时；
- 主机已经移除了部分遗物，客机没应用，数据分叉。

当前策略：
- 先关交易 UI；
- `RelicCmd.Obtain` 在第一次 await 前已经把遗物加入；
- 不 await 后续 `AfterObtained`；
- 奖励 UI 自己弹出，Commit 先完成。

### Commit 仍缺 ACK/回滚

当前 host 本地成功就广播 commit；客机失败仍按成功关闭选项。  
正式版应增加：
- 客机应用 ACK；
- host 收齐 ACK 再 finalize；
- 失败回滚或发送完整 run snapshot 重同步。

## 5. 游戏 API 发现方法

1. 先搜 `sts2.xml` 的 member 名。
2. 用 ilspy 看具体类：

```powershell
& tools\ilspy\ilspycmd.exe -t 'MegaCrit.Sts2.Core.Nodes.Rooms.NRestSiteRoom' `
  'D:\Game\...\data_sts2_windows_x86_64\sts2.dll'
```

3. 看游戏自己的实现例子：
   - `MendRestSiteOption` 用了 `PlatformUtil.GetPlayerName`；
   - `RestSiteSynchronizer` 控制选项生命周期；
   - `NRestSiteRoom.UpdateRestSiteOptions` 是私有的，需要反射/Godot Call。

不要凭直觉猜 API；STS2 还在 EA，版本会改。

## 6. 测试作弊

- 自动 1 HP 默认关闭。
- F8/F9 会改状态，正式联机稳定性测试不要按。
- 如果按 F9，必须 host 按，让广播同步两端；客机单独按只改自己。
- 测试日志只记录休息处，不要用它调试战斗。

## 7. 打包/安装（0.1.0 起）

- 发布包只放 **manifest + dll + pck**，不放安装脚本；官方只有“工坊订阅”和“复制到 `Mods\<Id>\`”两种安装方式。
- 测试用的 `install.bat` / `uninstall.bat` 只留在 `packaging/`，永远不进 `content/`。
- 依赖：RitsuLib + JmcModLib；**BaseLib 不需要**（RitsuLib 自带兼容层）。
- pck 导出前确认非运行时目录（`scripts/`、`docs/`、`packaging/`、`RelicTradeCode/`）有 `.gdignore`，
  否则测试截图/设计稿会被打进 pck（本项目曾从 440 KB 涨到 9.6 MB）。
- 发布前必须 `src\ModUpload\verify.cmd RelicTrade` 全绿（退出码 0）。
- 发布构建日志应看到：

```text
[RelicTrade] RelicTrade 0.1.0 initialized.
```

## 8. 代码规范

- 新 UI 入口先找 `TradeUi`，不要另建一套 root。
- 新网络消息先改 `TradeNetMessage` + `HandleMessageAsync` + host/client 两条路径。
- 新增状态必须考虑：host、client、timeout、abort、disconnect、run reset。
- 新增文案必须 zhs/eng 同步，并更新 `docs/localization/usage.md`。
- 新增测试事件要加到本文档/`testing-and-logs.md`。
- 提交前至少：
  - `dotnet build` 0 error；
  - 部署后启动日志无 RelicTrade 异常；
  - 双开跑一次交易；
  - 检查 `RelicTrade.pck` 是否含最新本地化/PNG。

## 9. 发布与打包（0.1.0 实测踩坑）

### 工坊规则第 6 条：文件读写走 ModStorage

- 所有本地文件读写改成 `ModStorage.For("RelicTrade")`（交易计数、错误报告）；
  游戏版本读 `ModHelper.GetGameVersion()`，不要直接读 `release_info.json`。
- ModStorage 的实际目录是 `mod_data\relictrade-<hash>\data\`，不是 Mod id 原名；排查时按 `run_trade_counts.json` 搜。
- 审核扫描会检查 P/Invoke、`Process.Start`、`Assembly.Load*`、`DynamicMethod`；本项目都没有。

### 计数持久化：挂错钩子会“写了却没保存”

- `RunManager.ToSave` 也会被校验/摘要等不写盘的路径调用；“保存并退出”和 `console room` 跳房间
  根本不写 run 文件。曾因此在 ToSave 里记录计数，导致读档时金币回到起点、计数还是新值。
- 正确钩子：`RunSaveManager.SaveRun(SerializableRun, bool)` 后置（真正写文件的那一步）。
- 读档恢复按 seed；新 run 在 `SetUpNew*` 前缀清掉旧 seed。

### 并发提交不能动别人的本地会话

- `CompleteLocal` 必须带 tradeId 守卫；host 处理另一对提交时调用它，会清掉/关掉自己正开着的窗口。
- 同理 `TradeUi.CloseAll()` 只在“本机是这笔交易参与者”时调用。

### 离线多人读档要求 host 的 clientId 匹配

- `CanonicalizeSave` 要求 `localPlayerId ∈ save.Players`；离线 host 在 run 里的 netId 是 **1**，
  所以读档测试要用 `--clientId=1`，用 1001 会报“失效存档”（工具/环境问题，不是 mod bug）。

### pck 导出

- Godot Mono 需要 `DOTNET_ROOT` 指向工作区 dotnet、`DOTNET_ROLL_FORWARD=Major`；
  直接写游戏目录可能失败，先导出到 `tools\temp` 再复制。
- 导出后看 pck 大小是否异常（本项目正常约 440 KB，误打包时 9.6 MB）。

