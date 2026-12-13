# Team Revive 测试记录

> 状态：**0.1.0 正式版**。正式包不包含 TestPilot 接入、独立战斗日志或逐回合诊断日志。
> 完整用例矩阵见 [test-plan.md](test-plan.md)；原始证据在 `src/TestPilot/out/TeamRevive/`。

## 1. 环境

- 游戏：Slay the Spire 2 v0.115.0
- 构建：TeamRevive 0.1.0
- 多开：`src/TestPilot/scripts/multiclient.ps1`（测试期工具，不进入正式包）
- 观测：`state` 的 `modStates.TeamRevive`、`preview_card` / `aim_card`、截图
- 证据根：`src/TestPilot/out/TeamRevive/`

## 2. 已通过

- **复活闭环**：倒地 HP 锁 1、紫条、攻击扣条、打空复活、额外回合、二次倒地。
- **多人倍率**：2/3/4 人攻击缩放；关闭缩放后按原值。
- **毒/灾厄**：直接毒/灾厄不缩放；毒原生 tick；复活清毒/灾厄；攻击附带灾厄=攻击值。
- **JMC 参数**：衰减、多人缩放、复活惩罚、下限开关。
- **H 组塞牌**：MechaKnight BURN、Myte TOXIC、`TUTOR` 给倒地者选牌均被拦截，不卡回合。
- **E 组**：E1 妖精瓶优先、E2/E5 首次倒地不消耗蜥蜴尾巴/妖精瓶、E3 战斗结束治疗。
- **F 组**：F5（含 F7/F9/F11）、F6 咬人卷轴不损失 MaxHp。
- **Osty/ByrdSwoop**、左上角 HUD、总扣条伤害数字。
- **J3**：客机本地表现一致。

## 3. 关键证据

| 主题 | 目录 |
|---|---|
| 复活/额外回合 | `2026-12-13-revive-flow/` |
| 毒/灾厄改版 | `2026-12-13-poison-rework/` |
| JMC 参数 | `2026-12-13-settings/` |
| H1/H3/H4 | `2026-12-13-h1-h3-h4/` |
| 塞牌/白名单 | `2026-12-13-whitelist/` |
| 派生灾厄/数字 | `2026-12-13-deriv-doom/`、`2026-12-13-total-number/` |
| HUD/Osty | `2026-12-13-ui-osty/` |
| E/F6 | `2026-12-13-ef6/` |

## 4. 尚未覆盖

- **E4**：Buffer / Intangible / 幸运补药与倒地条的交互定义。
- **F16**：非毒、无来源 `Unblockable+Unpowered` 伤害是否被毒 tick 分支误判。
- **J2**：客机断线重连后的濒死状态/条值/次数恢复。

正式版不再写独立战斗日志；如需排查，使用游戏 `godot.log` 中 `[TeamRevive]` 开头的异常行。
