# 架构 / Architecture

## 1. 总览

`RelicTrade` 是主机权威（host-authoritative）的交易 Mod：

```text
休息处选项
  └─ RelicTradeOption.OnSelect
       ├─ 本地玩家：TradeUi.ShowPicker → invite_request
       └─ 远程玩家：等待 host 广播/超时
            └─ TradeManager（host）
                 ├─ 校验：玩家、金币、行动、遗物、锁
                 ├─ invite → target
                 ├─ invite_response → start
                 ├─ selection/state
                 └─ commit → 所有 peer 本地应用
```

主机负责创建/校验/提交；客机只提交自己的选择、确认和响应。  
**遗物移除/获得、金币扣除不是网络命令**，每个 peer 必须在本地对同一份 commit 执行。

## 2. 文件职责

| 文件 | 职责 | 关键类型/方法 |
|---|---|---|
| `Entry.cs` | 初始化 Harmony、Jmc 配置、RitsuLib、TradeManager、测试作弊 | `Entry.Initialize` |
| `Trade/TradeManager.cs` | 网络消息分发、host session、local session、invite/selection/commit/timeout/collision | `OnSelect`, `HostInviteAsync`, `TryCommitAsync`, `OnCommitAsync` |
| `Trade/TradeNetMessage.cs` | Sidecar 传输 DTO；单消息类型 + 可选字段 | `Kind`, `TradeId`, `A/B`, `Price/Share`, `RelicIndex*` |
| `Trade/TradeConfig.cs` | 价格规则 | `ComputePrice`, `ShareOf` |
| `Trade/TradeSettings.cs` | JmcModLib 配置扫描 | `[Config]`, `[UIToggle]`, `[UISlider]` |
| `Trade/TradeEligibility.cs` | 遗物是否可交易、队友是否有可交易遗物 | `IsTradable`, `HasTradableRelic`, `CanOpen` |
| `UI/RelicTradeOption.cs` | 休息处选项的标题、描述、OnSelect | `IModRestSiteOptionCustomTitle` |
| `UI/TradeUi.cs` | 纯代码 Godot UI；所有界面和资源加载 | `ShowPicker`, `ShowInvite`, `ShowWindow` |
| `UI/TopBarStatus.cs` | RitsuLib 原生顶部栏指示器：循环箭头 + 下次交易总价，单人 run 隐藏 | `Initialize`, `IsMultiplayerRun` |
| `Integration/TopBarTipPatch.cs` | 顶栏按钮悬停提示换成 `trade_ui` 文案（避免覆盖原版 `static_hover_tips`） | `Install` |
| `Integration/RestSiteOptionGeneratePatch.cs` | Harmony patch，把选项加入休息处 | `Transpiler/Postfix` |
| `Integration/RestSiteLogPatch.cs` | 休息处测试日志 hook | `OnRestSiteBegin` |
| `Testing/TestCheats.cs` | TEST_BUILD 热键和测试遗物 | `Ctrl+F6..F9` |
| `Testing/RestSiteTestLog.cs` | JSONL 日志 | `Event`, `OnRestSiteBegin` |
| `Diagnostics/ErrorReport.cs` | 正式版短错误文本 | `Install`, `Write` |

## 3. 主机/客机状态

### 主机

```text
HostSessions: tradeId -> HostTradeSession
PlayerLocks: netId -> tradeId
CommitGate: 串行化 commit
```

`HostTradeSession`：

```text
TradeId, A, B
Price, Share
Phase: Inviting/Selecting/Committing/Committed/Aborted
IndexA/IndexB, RelicIdA/RelicIdB
ConfirmedA/ConfirmedB
Committing
```

### 本地（每个 peer）

```text
_local: LocalTradeSession
RemoteWaiters: netId -> TaskCompletionSource<bool>
```

`LocalTradeSession`：

```text
TradeId, A, B, IsInitiator
Price, Share
MyIndex/MyRelicId, OtherIndex/OtherRelicId
MyConfirmed/OtherConfirmed
Started, TimeoutStarted
Completion: TaskCompletionSource<bool>
```

`OnSelect` 返回的 `Task<bool>` 决定休息处选项是否算成功执行。  
`CompleteLocal(true/false)` 必须完成 TCS，否则休息处会一直等待。

## 4. 消息协议

`TradeNetMessage.Kind`：

| Kind | 方向 | 用途 |
|---|---|---|
| `invite_request` | client → host / host 自己 | 请求向目标发起邀请 |
| `invite` | host → target | 目标弹出接受/拒绝 |
| `invite_response` | target → host | 接受/拒绝 |
| `start` | host → 双方 | 交易开始，进入选择 |
| `selection` | client → host | 选择/确认变化 |
| `state` | host → 双方 | 广播价格、选择、确认状态 |
| `commit` | host → 双方 | 最终交换数据 |
| `abort` | host → 双方/单方 | 取消、拒绝、超时、断线、碰撞、校验失败 |

字段是按 kind 共享的“大结构”，不是每种消息一个类；这是测试版的紧凑取舍，新增 kind 时要同步：
- `TradeNetMessage` 字段；
- `HandleMessageAsync` 分发；
- 日志/校验；
- 所有 peer 的本地应用路径。

## 5. 交易流程

### 5.1 发起

```text
A 点击交换
→ OnSelect(A)
→ 创建 LocalTradeSession（IsInitiator=true）
→ ShowPicker
→ 选择 B
→ BeginInvite：记录金币/价格，发 invite_request
```

主机收到后 `HostInviteAsync` 依次校验：

1. 玩家都存在；
2. host session 是否重复；
3. 双方是否已被 lock（同 pair 的互相邀请走 collision，不同 pair 返回 Busy）；
4. 双方金币 ≥ share；
5. 双方有可交易遗物；
6. 双方有休息行动；
7. 创建 `HostTradeSession`、加锁；
8. 给 B 发 `invite`。

校验失败必须记录 `trade_invite_rejected`（reason、gold、action、relic、lock），并给发起方 abort。  
邀请不要在校验前发出去，否则目标会收到一个必然失败的邀请。

### 5.2 互相同时邀请（collision）

规则：**先到 host 的邀请获胜**。

```text
A→B 先到：创建 HS1，锁 A/B，给 B 发 invite
B→A 后到：PlayerLocks 已存在且 pair 相同
→ HandleMutualInvite(existing=HS1, second=B→A)
   → 只 abort B 的第二笔 outgoing session
   → 重新给 B 发 HS1 的 invite
```

关键点：
- 不能 abort 第一笔；否则双方都被清空。
- 重新发 HS1 invite，因为 abort 第二笔时客户端 UI 会 `CloseAll`，可能把刚显示的 HS1 邀请一起关掉。
- 客户端 abort 处理必须校验 `message.TradeId == _local.TradeId`；旧 abort 不得关闭新交易。
- `JoinAsTargetAsync` 若发现本地还有不同 TradeId 的 outgoing session，先完成旧 TCS，再以 `IsInitiator=false` 创建目标 session。

### 5.3 选择/确认

- 本地选择通过 `selection` 发给 host。
- host 校验 index + relic id，更新 `HostTradeSession`，广播 `state`。
- 双方都确认后，host 进入 `TryCommitAsync`。
- UI 层只负责显示 `LocalTradeSession`；不要在这里改 host 数据。

### 5.4 Commit

`TryCommitAsync`：

```text
CommitGate.WaitAsync
校验双方 session/relice id/rarity/duplicate/gold
host.Committing=true; Phase=Committing
BroadcastState
TradeUi.CloseAll
TransferRelicsAsync(a,b,relicA,relicB,share)
_tradeCount++
构造 commit
Broadcast(commit)
ScheduleReAddOption（仅 InfiniteTrades）
CompleteLocal(true)
CompleteRemoteWaiters
HostSessions.Remove / ReleasePlayerLocks
ScheduleRestSiteUiRefresh
```

`OnCommitAsync`（每个客机）：

```text
按 TradeId 判断本地是否就是这一对
SyncTradeCount(message.TradeCount)
按是否本对：CloseAll（本对）/ RefreshPrice（别人）
ApplyCommitLocallyAsync(message)   ← 所有 peer 都要执行
本对：ScheduleReAddOption + CompleteLocal(true) + ScheduleRestSiteUiRefresh
非本对：不关窗、不 CompleteLocal，只刷新价格
CompleteRemoteWaiters
```

> `commit` 的 `Broadcast` 覆盖所有装了本 Mod 的 peer，不只是 A/B 两人。  
> 这是“另一对成交后价格变化”能同步到所有人、且所有人本地遗物/金币一致的前提。

`TransferRelicsAsync`：

```text
ToSerializable both
RelicCmd.Remove both
FromSerializable -> newForB/newForA
ObtainDetached(newForB,b)
ObtainDetached(newForA,a)
PlayerCmd.LoseGold(share,a)
PlayerCmd.LoseGold(share,b)
```

### 5.5 为什么 ObtainDetached

玩具盒/木札的 `AfterObtained` 会弹奖励选择并 `await` 玩家操作。  
如果交易流程 `await RelicCmd.Obtain`，Commit 会一直卡住，交易窗又挡住奖励 UI，最后超时并产生半提交。

当前策略：

- 先关交易 UI；
- `RelicCmd.Obtain` 在第一次 await 前已经同步把遗物加入玩家；
- 不 await 后续 `AfterObtained`，让奖励 UI 自己弹出；
- 异常写 `ErrorReport`。

这是测试版权衡；正式版若要做严格事务，应把“遗物入包成功”和“拾取效果完成”分开跟踪。

## 6. 超时/断线/取消

- 邀请 30 秒、选择 60 秒左右；`ArmTimeout` 只启动一次。
- 超时后 `FailHost`/`AbortLocal` 释放 session 和 locks，完成所有等待 TCS。
- 断线：`HandleDisconnect` 找到受影响 host session，分别 abort 双方。
- `ResetForRun` 切换 run 时完成 `_local` 和 `RemoteWaiters`，避免旧 TCS 永久等待。
- `AbortLocal` 的 abort 消息在客机必须匹配 TradeId，防止碰撞/旧消息误杀新交易。

## 7. UI 结构

`TradeUi` 是静态类，使用 `NRun.Instance.GlobalUi` 下的单个 `_root`：

```text
_root (Control, ZIndex 1000)
 ├─ _background (ColorRect)
 └─ CenterContainer
     └─ NinePatchRect panel
         └─ MarginContainer
             └─ VBoxContainer
```

- `EnsureRoot` 只创建一次；存在则复用。
- `Build` 先 `ClearContent`（RemoveChild + QueueFree，不在信号中 Free），再创建面板。
- `CloseAll` 隐藏 + QueueFree 根节点。
- 三个页面：Picker、Invite、Window。

UI 细节见 [ui-and-assets.md](ui-and-assets.md)。

## 8. 休息处选项刷新

`RestSiteSynchronizer` 在 `OnSelect` 完成之后才移除选项。我们的 `ScheduleRestSiteUiRefresh` 不能只延迟一帧：

```text
CompleteLocal(true)
→ TCS 完成（异步 continuation）
→ 游戏清理选项
→ 我们的刷新可能过早执行
```

当前实现：

- 下一帧；
- 0.25 秒；
- 0.75 秒。

调用 `NRestSiteRoom.UpdateRestSiteOptions`（反射缓存 `MethodInfo`，失败回退 `Call`）。  
出现 `RestSiteOptionHoveredMessage IndexOutOfRange` 通常表示数据已清空但 UI 按钮还在，优先检查这里。

## 9. 配置

`TradeSettings` 由 JmcModLib 扫描：

```text
PriceEnabled
BasePrice       0..200 step 10
PriceStep       0..100 step 10
InfiniteTrades
```

`TradeManager.Config` 每次读取 `TradeSettings.Current`，主机以主机配置为准。  
`ScheduleReAddOption` 只在 `InfiniteTrades` 且有帐篷/可继续行动时重新加选项。

### 9.1 价格是“活价”

`TryCommitAsync` 在 Commit 那一刻用 `ComputePrice(_tradeCount)` 重新计算，不使用邀请时锁定的价格。  
因此：

- 交易进行中另一对先成交 → 这一对的结算价上涨；
- 每台 peer 收到 `commit` 后 `SyncTradeCount`，交易窗（`TradeUi.RefreshPrice`）和顶部指示器同时刷新；
- 主机自己不会收到自己的广播，所以在 `_tradeCount++` 之后主动 `TradeUi.RefreshPrice()`；
- `TradeUi.MakeSwapArrow` 直接读 `TradeManager.CurrentPrice`，不读 `session.Price`，保证“显示 = 实际扣款”；
- 金币校验在 Commit 时按活价重跑，付不起就 `NotEnoughGold`/`PartnerNotEnoughGold` 失败。

## 10. 已知架构风险

1. **Commit 没有 ACK/回滚**：host 本地应用成功后广播；客机应用失败仍 `CompleteLocal(true)`。正式版需要 ACK/快照重同步/回滚。
2. **Detached pickup**：奖励 UI 和交易完成时序分离，错误只能记录。
3. **单消息大结构**：字段随 kind 共享，新增协议容易漏字段/漏校验。
4. **TradeManager 较大**：网络、状态机、UI 编排、休息处刷新耦合；稳定后可按 `TradeProtocol` / `TradeHost` / `TradeCommit` / `RestSiteOptionSync` 拆。
5. **UI 全量重建**：`UpdateWindow` 每次重建整窗；功能简单但会丢滚动位置/产生分配，后续可做增量更新。

## 11. 交易计数与存档点恢复

`tradeCount` 决定价格，但游戏 run 存档没有可扩展字段，所以用旁路存储：

```text
RunManager.SetUpNew*（新 run）           → TradeRunStore.Clear(seed)
RunSaveManager.SaveRun(SerializableRun)  → TradeRunStore.Save(seed, _tradeCount)   （真正写盘时）
加载 run（新 RunState）                  → EnsureRunState → TradeRunStore.Load(seed) → _tradeCount
```

要点：

- **只挂在真正写文件的 `RunSaveManager.SaveRun`**；`RunManager.ToSave` 也会被校验/摘要等不写盘路径调用，
  曾经因此出现“旁路已记录、存档文件没更新”的错位。
- “保存并退出”本身不写 run 文件；进入新房间/新地图点才写。所以 SL 后计数等于最后一次真实存档点的值。
- 存储走 `ModStorage.For("RelicTrade")`，文件 `run_trade_counts.json`，按 seed 保留最近 32 条。
- 加载后由主机广播一次 `count`，客户端 `ApplyHostTradeCount` 覆盖本地，避免各端旁路不一致。

## 12. 并发提交与本地会话守卫

- 主机用 `CommitGate` 串行处理所有提交（两对同时提交按到达顺序结算）。
- `CompleteLocal(result, tradeId)` 只在本机 `_local.TradeId == tradeId` 时清会话；
  否则 host 处理“另一对”的提交会把自己正开着的窗口一起关掉。
- `TradeUi.CloseAll()` 只在“本机是这笔交易的参与者”时调用（`host.A/B == LocalNetId`）。
- 提交时重新校验：遗物存在/可交易/同稀有度/金币/行动次数（`HasRestAction`），
  避免邀请等待期间目标改选其他休息选项后仍能成交。
- 交易窗开着时别人成交：`SyncTradeCount` 更新计数，`TradeUi.RefreshPrice()` 只刷新价格、不关窗。

