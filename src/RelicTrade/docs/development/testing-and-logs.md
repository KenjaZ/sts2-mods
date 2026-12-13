# 测试、多开与日志

> 最后更新：2026-12-12。测试工具是工作区的 `src\TestPilot`（不在发布包里）；
> 发布包本身不含任何测试热键、日志或测试控件。

## 1. 两种构建

| 构建 | 命令 | 用途 |
|---|---|---|
| 测试构建 | `-p:TestBuild=true` | 编译 `TestCheats`、`UiProbe`、`RestSiteTestLog`、TestPilot 接入 |
| 发布构建 | `-p:TestBuild=false` | 以上全部剔除；不写日志、不注册测试控件 |

测试构建才有热键（仅聚焦窗口生效，联机稳定性测试不要按）：

| 热键 | 功能 |
|---|---|
| `Ctrl+F6` | 当前战斗敌人 1 HP（host/单机） |
| `Ctrl+F7` | 当前战斗敌人死亡（host） |
| `Ctrl+F8` | host 广播测试遗物 |
| `Ctrl+F9` | 自动 1 HP 开关（默认关） |

## 2. 多开与驱动

用 TestPilot 的 `multiclient.ps1` / `3p-trade.ps1`（`src\RelicTrade\scripts\e2e\`）：

- host 用 `--clientId=1`（读档测试要求玩家 id 与存档一致）；客户端 `1002/1003/1004`；
- 分辨率 `1280x720` 窗口化；`--force-steam=off --fastmp=host|join --log`；
- 先让 host 到角色选择，再逐个起客户端；
- 交易自动化依赖 TEST_BUILD 登记的 `rt_*` 控件：`rt_pick_<netId>`、`rt_invite_accept/decline`、
  `rt_my_relic_<i>`、`rt_their_relic_<i>`、`rt_confirm`、`rt_cancel`。

完整环境准备、常见错误与校验见 `src\TestPilot\docs\multiclient-setup.md`。

## 3. 日志（仅测试构建）

```text
游戏根目录\RelicTradeTest\run_<时间>_<Host|Client>_<NetId>_<后缀>.log   # JSONL，一行一个事件
%APPDATA%\SlayTheSpire2\logs\godot.log                                  # 游戏日志（两种构建都有）
```

每行字段：`pid / role / netId / tradeCount / nextPrice / nextShare / evt / data`。

常用事件：

| 事件 | 含义 |
|---|---|
| `trade_option_selected` | 点了休息处“交换” |
| `trade_invite_send` / `trade_invite_accepted` / `trade_invite_collision` | 邀请/接受/双方同时邀请 |
| `trade_local_select` / `trade_ui_show` | 选遗物 / 交易窗刷新（带价格） |
| `trade_commit_begin` / `trade_result` / `trade_commit_host` | 提交开始 / 结果（价格、金币、遗物）/ 主机完成 |
| `trade_abort_local` | 失败原因（`PostTradeDuplicate`、`NotEnoughGold`、`NoAction` 等） |
| `trade_readd_option` / `trade_readd_skip` | 交易后选项重加 / 跳过原因（`infinite=false`、`no-action`） |
| `trade_run_save` / `trade_run_reset` / `trade_run_new` | 计数写盘 / 读档恢复 / 新 run 清除 |
| `trade_target_window` / `trade_target_no_option` | 目标方直接开窗 / 无选项时干净取消 |

计数存储：`%APPDATA%\SlayTheSpire2\default\<clientId>\mod_data\relictrade-<hash>\data\run_trade_counts.json`
（`ModStorage`，按 seed 记录）。

## 4. 发布前必跑

1. 发布构建 0 error，且启动日志出现 `RelicTrade 0.1.0 initialized.`；
2. 发布包不含 `TestPilot` / `cheats ready` / `RelicTradeTest`；
3. `src\ModUpload\verify.cmd RelicTrade` 全绿；
4. 一拍两散法（2 人一笔交易 + 一笔失败用例）确认提交路径；
5. 如有改动存档逻辑：2 人交易 2 笔 → 进入新房间写盘 → 保存退出 → 读档，确认 `restored=2`。

## 5. 测试归档

`src\TestPilot\out\relic-trade\`（永久保留，只增不删）：

- `relic-trade-20261211-1946/`：双人首测；
- `relic-trade-3p/`：三人连续交易/失败用例；
- `relic-trade-4p-20261212/`：四人并发、兜底、需求核对；
- `2026-12-12-persistence-concurrency/`：计数持久化 + 并发关窗回归；
- `2026-12-12-smoke-b7/`：B7 修复冒烟。

## 6. 当前测试边界

- 断线、玩具盒/木札并发、免费模式只做代码审查，未单独实测；
- 读档恢复到最后一次真实存档点（“保存并退出”本身不写盘；进入新房间才写）；
- 只测过简中/英文界面。
