# 来自 RelicTrade 的反馈：用 TestPilot 实测双人交易

> 日期：2026-12-11
> 环境：游戏 **v0.115.0**，bridge 0.1.0，两个离线副本 1001(host)/1002(client)
> 运行产物：`out/relic-trade/relic-trade-20261211-1946/`（两份 RelicTrade JSONL + 两份 godot 日志 + README）

## 1. 结论

TestPilot 的“眼睛 + 手”已经够用：**全程无人点击**，我通过 `call press / console / targets / screenshot / state`
完成了 建大厅 → 选人 → 开局 → 跳休息处 → 发遗物 → 邀请 → 接受 → 选遗物 → 确认 → 结算 的完整流程。

结果：金币 99 → 74（各付 25），草莓 ↔ 金刚杵 互换，两端状态一致。

## 2. 实际用到的调用

```text
call ping '{}' 1001
call press {"id":"RootSceneContainer/MainMenu/Submenus/MultiplayerSubmenu/ButtonContainer/HostButton"} 1001
call press {"id":".../ConfirmButton"} 1001
call console {"command":"room RestSite"} 1001
call console {"command":"relic add STRAWBERRY"} 1001
call targets 1001                       # 读 RelicTrade 登记的 rt_*（id/kind/data/rect/enabled）
call press {"id":"rt_pick_1002"} 1001
call press {"id":"rt_invite_accept"} 1002
call press {"id":"rt_my_relic_1"} 1001
call press {"id":"rt_confirm"} 1001
call screenshot {"maxWidth":1280} 1001
call state {"detail":"full"} 1001
```

`targets` + 登记 id 是这轮最值钱的能力：交易窗的遗物格没有文本，黑盒只能靠坐标猜，登记后
`press {"id":"rt_my_relic_1"}` 一次命中。

## 3. 发现的问题（按优先级）

> **2026-12-12 状态更新**：P1（`query`）已实现，`query {"what":"states"}` 与 `state.modStates` 都可用；
> P7（附魔屏）已把 `NDeckEnchantSelectScreen` 加入 `card_select` 并加启发式；P8（press disabled）
> 已改为默认返回 NotYet（plan 会重试到超时）。以下保留原始反馈供追溯。

### P1. `query` 命令不存在，`RegisterState` 无法读取

`TestPilot.Api.RegisterState` 登记成功（我们日志里有 `testpilot_state_registered`），但 bridge 0.1.0 的
`Commands.Names` 里没有 `query`，外部读不到 `states`。文档 README 里写了 `call query {"what":"states"}`，实际会
`unknown command 'query'`。

建议补上（`bridge/Sts2Bridge/src/Commands.cs`）：

```csharp
public static readonly string[] Names = [ ..., "targets", "register", "clear_hover", "query" ];

case "query":
    return JsonNode.Parse(TargetRegistry.Query(Args.Str(a, "what") ?? "states"));
```

`TargetRegistry.Query` 已经支持 `screen / targets / texts / states`，不用另写逻辑。
补完后 `call query {"what":"states"}` 会返回 `{ "RelicTrade": { ... } }`。

### P2. PowerShell 5.1 传 JSON 给 CLI 会被吞引号

`sts2-mcp call press '{"id":"x"}' 1001` 在 PS 5.1 下实际到达进程的是 `{id:x}`，CLI 直接 JsonReaderException。
这不是 sts2-mcp 的 bug，但凡是 Windows PowerShell 用户都会踩。

我这轮在 `src/TestPilot/_bridge.ps1` 加了一个用 `ProcessStartInfo` 自己拼参数的小包装（`Invoke-Bridge`），
建议二选一：把它并进 `_env.ps1`，或在 README 里给一段“怎么在 PowerShell 里安全传 JSON”的示例。

### P3. `buttons` 的 id 里有 Godot 自动名 `@Control@1285`

同一屏重建后编号会变（我们交易窗每帧可能重建）。对被测 mod 的控件，`Api.Register` 能解决；
但对游戏原生控件（如休息处选项）只能靠文本匹配。建议加：

```text
call press_type {"type":"NRestSiteButton","index":2}     # 过滤 enabled/visible 后的第 N 个
```

这比路径稳定，也不依赖 mod 配合。

### P4. 角色选择：锁定角色可点，但 Confirm 会消失

新档案只解锁铁甲战士。点锁定角色后 `ConfirmButton` 直接从 `buttons` 里消失（不是 disabled），
脚本会卡住。建议：

- `start_coop` / `select_character {"index":0}` 这类高层命令，内部处理解锁判断；或
- 至少在 `buttons` 里把“当前角色是否锁定”标出来（例如 `text` 给“锁定”）。

### P5. 残留的 bridge 实例文件会干扰

19:07 留下的 `bridge/instances/10732.json`（进程早已退出）和新实例同时存在，clientId 还重复。
建议 CLI 启动时清理 `pid` 已不存在的记录，或按 `startedAt` 取最新。

### P6. `texts` 的 `path` 不能直接喂给 `press`

`texts` 以 `CurrentScreenNode()` 为根算路径，`press` 以 `NGame` 为根，两者不一致；文档里容易误导。
建议统一成同一种根，或在 `texts` 输出里加 `globalPath`。

### P7. `classify` 认不出 `NDeckEnchantSelectScreen`，`fallback` 不动作

0.115 里锻造/附魔打开的实际类型是 **`NDeckEnchantSelectScreen`**，但 `Screens.KindOf` 的白名单是

```csharp
"NDeckUpgradeSelectScreen" or "NCardSelectScreen" or "NChooseACardSelectionScreen" => "card_select"
```

所以四开时四端都得到：

```text
classify -> screen=NDeckEnchantSelectScreen kind=unknown known=false actions=cancel,confirm
fallback -> did=none
```

`fallback` 对白名单外的屏直接 `did=none`，于是测试方只能手动 `Close`，**卡牌附魔被整体跳过**。
你们内部验证的“锻造选牌屏 classify = card_select”在当前版本这个类型名上不成立。

建议：把 `NDeckEnchantSelectScreen` 加进 `card_select`（或按“含 Enchant/Upgrade”做前缀匹配），
并补一条实测：进锻造选牌屏 → `classify=card_select`、`fallback` 能 `cancel`（或 `选前 N` + 确认）。
相关日志：`out/relic-trade/relic-trade-4p-20261212/logs/godot2026-12-12T00.02.00.log`（该屏出现前后）。

### P8. `press` 点 disabled 控件不报错，直接静默无效

对方还没选好遗物时，`rt_confirm` 的 `data.enabled=false`，但 `press {"id":"rt_confirm"}` 仍然成功返回，
只是回调里判断不满足后 return——脚本看起来“按了但没反应”。
建议 `press` 返回 `disabled: true`（或要求 `force` 才能按 disabled 控件），并用测试脚本的日志告诉调用方
“这次点击没有生效”。

## 4. 小建议（不急）

- `state` 里加 `modStates`（等价于 P1 的 `states`），这样只调一个命令就能拿到玩家+mod 状态。
- `press` 支持 `{"text":"交换"}`（按可见文本找）会省掉一次 `buttons` 查询——现在 `press` 只吃 id。
- `screenshot` 已经是 base64，建议 README 里给一段“存盘”的两行 PowerShell/Python 示例。

## 5. 需要你们确认

- `query` 是计划内但没发出来的，还是被砍了？如果加，字段名用 `states` 还是 `modStates`？
- 是否有计划支持 4 人副本（`clientId=1003/1004`）？我们下一步想测两对并发。

## 6. 日志怎么读

- 双人首测：`out/relic-trade/relic-trade-20261211-1946/README.md`
- 三人回归：`out/relic-trade/relic-trade-3p/README.md`
- 四人并发 + 兜底 + 存档/加载：`out/relic-trade/relic-trade-4p-20261212/SUMMARY.md`（含四端 JSONL、godot 日志、截图、计数旁路文件）

要点：

- 每行 `pid/role/netId/tradeCount/nextPrice/nextShare`；
- `role/netId` 在进 run 之前是 `unknown/0`，之后刷新；
- 支付价看 `trade_commit_begin/result` 的 `data.price/share`，`nextPrice` 是下一笔的价格；
- 计数持久化：`trade_run_save`（游戏写盘时）与 `trade_run_reset`（加载/新 run）的 `seed/restored/previousCount`；
- 四人局文件名形如 `1001-<pid>.jsonl`，可直接按 clientId 对齐。
