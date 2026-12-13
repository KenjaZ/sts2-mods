# 交接状态 / Handoff

> 最后更新：2026-12-12。项目已发布 0.1.0，本文是交接的当前状态；
> 旧的阶段记录已删除，历史信息见 `docs/legacy/root-README.md` 与 `src/TestPilot/out/relic-trade/` 的测试归档。

## 1. 发布状态

| 项 | 值 |
|---|---|
| Mod | `RelicTrade` / Relic Trade |
| 版本 | **0.1.0**（2026-12-12） |
| 游戏 | 支持 **0.114+**；在 **0.115.0 public-beta** 上完成 2–4 人实测 |
| 依赖 | STS2-RitsuLib 0.6.18+、JmcModLib 1.10.0+（不需要单独的 BaseLib） |
| 工坊 | ID `3854831833`，`private` 上传待审核；玩家侧已订阅验证 |
| 发布包 | `dist\RelicTrade-v0.1.0.zip`；上传工作区 `src\ModUpload\RelicTrade\` |
| 验证 | `src\ModUpload\verify.cmd RelicTrade` 9 项通过 / 0 警告 / 0 阻断 |

## 2. 已完成功能

- 休息处“交换”选项（`IModRestSiteOptionCustomTitle`，文案在 `trade_ui`）；
- 2–4 人主机权威交易：邀请/接受/拒绝/超时/断线/碰撞；
- 同稀有度、可交易、金币、行动次数校验；
- 价格：基础 50、每笔 +50、双方各付一半，JmcModLib 可配置（含免费/无限交易）；
- 并发：`CommitGate` 串行；两对可同时交易；别的提交不会关闭本机窗口；
- 交易后按帐篷/无限交易规则重加选项；
- 顶部栏“循环箭头 + 下次总价”，联机 run 显示，价格随提交/加载同步；
- 玩具盒/木札等 `AfterObtained` 用 detached obtain，不阻塞 Commit；
- 交易计数按存档点持久化：写盘时才记录，读档恢复（`trade_run_save` / `trade_run_reset restored=N`）；
- 文件存储走 `ModStorage.For("RelicTrade")`（工坊规则第 6 条）。

## 3. 已验证（证据在 `src/TestPilot/out/relic-trade/`）

| 场景 | 结果 |
|---|---|
| 2 人普通交易 | 50/25，双方金币与遗物正确互换 |
| 3 人连续交易（Common/Uncommon/Rare） | 价格 50/100/150；`trade_readd_option attempt=1` |
| 4 人两对并发 | 先 50、后 100，计数 1→2，四端一致 |
| 一方窗口开着时另一对成交 | 窗口保留，随后按新价 150 结算 |
| 四人同时发起 | 两笔并行、`locks=4` 对称；取消后 `sessions=0 / locks=0` |
| 重复遗物 / 稀有度不符 / 金币不足 | 拒绝且不扣款、不提交 |
| 存档点恢复 | 2 笔交易后进入新房间写盘 `count=2`，读档 `restored=2`，金币/价格一致 |
| 发布包加载 | `RelicTrade 0.1.0 initialized.`，无 TestPilot/cheats/测试日志 |

## 4. 已知限制（已接受）

- 断线、玩具盒/木札与另一对同时提交、免费模式（价格 0）未单独实测，只做了代码审查；
- 读档恢复到“最后一次真实存档点”，不是 Ctrl+S 式的内存快照；
- 无帐篷时每个休息处只能交易一次；交易消耗行动；
- 只测过简中/英文界面；
- 开发用 RitsuLib 0.6.18，工坊订阅者会拿到 0.6.21，未在同版本上复测（API 兼容风险低）。

## 5. 构建与发布

- 测试构建：`TestBuild=true`（含 TestPilot/日志/热键，**不进发布**）；
- 发布构建：`TestBuild=false` + `RunPckExport=true`；产物 dll ≈104 KB、pck ≈440 KB；
- 上传前：三个文件进 `src\ModUpload\RelicTrade\content\`，跑 `verify.cmd RelicTrade`；
- 发布后：保存 `mod_id.txt` / `uploaded_content.txt`，把工坊 ID 回填本文件与 `ModUpload/README.md`；
- 详细步骤见 `README.md` 与 `src\ModUpload\README.md`（工作区必读 §11）。

## 6. 文件入口

| 内容 | 路径 |
|---|---|
| 交易状态机 | `RelicTradeCode/Trade/TradeManager.cs` |
| 交易 UI | `RelicTradeCode/UI/TradeUi.cs`、`RelicTradeOption.cs` |
| 顶部价格 | `RelicTradeCode/UI/TopBarStatus.cs` |
| 计数持久化 | `RelicTradeCode/Trade/TradeRunStore.cs` |
| 生命周期补丁 | `RelicTradeCode/Integration/RunLifecyclePatch.cs` |
| 错误报告 | `RelicTradeCode/Diagnostics/ErrorReport.cs`（走 ModStorage） |
| 测试脚手架 | `RelicTradeCode/Testing/`（仅 TEST_BUILD） |
| 架构 | `docs/development/architecture.md` |
| 测试/日志 | `docs/development/testing-and-logs.md` |
| 踩坑/规范 | `docs/development/lessons.md` |

## 7. 下一步（发布后）

1. 等工坊审核 `approved` 后把可见性改 `public`；
2. 回填工坊 ID / 上传时间 / 审核结果到本文件与 `ModUpload/README.md`；
3. 玩家反馈里的 bug 按 `docs/development/testing-and-logs.md` 的流程复现（TestPilot + 归档）。
