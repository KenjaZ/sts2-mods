# Team Revive 交接

> 最后更新：2026-12-17
> 当前状态：**0.1.2 正式版**，主功能已冻结。

## 1. 当前产物

- 发布包：`dist\TeamRevive-v0.1.2.zip`（28,253 B，SHA256 `A13B1F78…`）
- DLL：58,880 B，SHA256 `52795734…`
- PCK：5,276 B，SHA256 `CE7ED69B…`
- 工坊内容：`src\ModUpload\TeamRevive\content\`
- 工坊配置：`src\ModUpload\TeamRevive\workshop.json`
- 封面：`src\ModUpload\TeamRevive\image.png`
- 实测预览：`src\ModUpload\TeamRevive\previews\01-downed.png`
- 工坊简介（BBCode）：`src\TeamRevive\docs\release\workshop-description.bbcode.txt`

构建、依赖、设置和安装说明见 [../../README.md](../../README.md)。

## 2. 已实现

| 模块 | 内容 |
|---|---|
| `DownedPower` | 死亡拦截、倒地态、复活条、敌人伤害归零、队友伤害/毒/灾厄扣条、HP 锁 1、禁止出牌/抽牌、自动跳过 |
| `DownedRules` | 多人倍率、衰减、复活惩罚、整数取整 |
| `DownedService` | 战斗挂守卫、倒地/扣条/衰减/复活/真死、只清理重定向伤害的 Osty/Wuppy、额外回合 |
| `DownedDamageReport` / Patch | 攻击伤害报告与派生的攻击附带灾厄 |
| `CardTargetPatch` / `RescueCardEligibility` | 单体牌白名单与指向倒地队友 |
| `CardInsertBlockPatch` | 倒地期间拦截新生成牌/跨玩家进手牌 |
| `HealthBarPatch` / `UiRefresh` | 紫色复活条、`cur/cap`、左上角 HUD 同步 |
| `TeamReviveSettings` | JmcModLib 五项设置：开关、下限、衰减、多人缩放、复活惩罚 |
| `HostSettingsSync` / Patches | 开局广播主机设置快照；客机仅内存应用，fail-closed |
| `DownedPowerReactionGuardPatch` | 倒地目标跳过 Thorns/FlameBarrier/Reflect/Impaled 等受击 Power 反应 |

当前规则见 [../gameplay/current-design.md](../gameplay/current-design.md)，技术细节见 [architecture.md](architecture.md)。

## 3. 已知缺口

1. **E4**：Buffer / Intangible / 幸运补药与倒地条的定义仍未定。
2. **F16**：非毒、无来源 `Unblockable+Unpowered` 伤害是否会被毒 tick 分支误判。
3. **J2**：客机断线重连后的濒死状态/条值/次数恢复；当前没有独立 resync 协议。
4. UI 简化：倒地者不显示原生绿色毒段；毒后 HP 数字可能被原生 UI 标绿。

## 4. 测试记录

测试矩阵和验收状态在 [test-plan.md](test-plan.md)，历史结果在 `src/TestPilot/out/TeamRevive/`。

已覆盖：2/3/4 人、毒/灾厄、攻击缩放、复活/额外回合、H1–H5 塞牌、Osty/ByrdSwoop、F5/F6、E1/E2/E3/E5、J3、JMC 参数。

2026-12-17 补测：主机惩罚 0 / 客机本地惩罚 100 时两端倒地条均 80/80，客机本地配置保持 100；`FIGHT_ME` 多段攻击整张牌结束只复活一次且后续段不扣 HP；倒地目标带 Thorns3 时不反伤。证据 `2026-12-17-host-sync-fixes/`。

2026-12-17 日志修复：联机 Combat #64/#66 在 `PaelsLegion.AfterSideTurnStart` 抛 NRE，回合循环死亡导致手牌无法打出。根因是倒地时旧逻辑杀掉所有宠物，包括不重定向伤害的 PaelsLegion；`paels_legion_die` 在异常前出现。现只清有 `DieForYouPower` / `WuppysLoyaltyPower` 的宠物，保留 PaelsLegion/Byrdpip/Byrdine，并已生成 0.1.2 包。

0.1.2 复测通过：本地 0.1.2 + TestPilot 2 人，1002 带 PaelsLegion 遗物倒地后结束回合，成功进入 round 2，无 `PaelsLegion.AfterSideTurnStart` NRE / `turn loop died`；状态仍为 downed（bar60/60）。证据 `2026-12-17-paels-legion/`。

## 5. 构建与发布

- 构建命令见项目 [README](../../README.md#构建)。
- 正式包不包含 `TestPilotLink`、`CombatLog` 或逐回合诊断日志；只保留启动/异常等少量日志。
- 上传前运行：

```powershell
cmd /c "cd /d D:\DSH Workspace\Mods\src\ModUpload && verify.cmd TeamRevive"
```

- 正式版目标：Slay the Spire 2 v0.115.0；依赖 RitsuLib >= 0.6.18、JmcModLib >= 1.10.0。
- 工坊依赖 ID：RitsuLib `3747602295`、JmcModLib `3747526103`。

## 6. 注意

- 工坊简介用 BBCode，不要粘贴 Markdown。
- 所有玩家必须使用同一版本 Mod 和依赖，否则联机握手会报 `ModMismatch`。
- 联机局五项设置以主机开局快照为准，一局内锁定；客机本地 JMC 配置不会被覆盖。客机未收到快照或主机广播失败时按关闭处理（fail-closed）。
- Git 提交/推送/工坊上传由仓库管理员或用户执行。
