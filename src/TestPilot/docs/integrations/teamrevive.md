# TeamRevive × TestPilot 接入评估

> 日期：2026-12-12　对象：`src\TeamRevive`（v0.1.0-test）　结论：**主体能力够用，缺双人实战验证和断言库**

## 1. TeamRevive 要测什么

按 `docs/development/handoff.md` 与 `architecture.md`，首轮只需验证：

1. 双人联机战斗能正常开始、回合能同步。
2. 队友 HP 归 0 时被拦截成“倒地”（HP 锁 1、紫色复活条 `BarCurrent/BarMax`、`DownedCount`）。
3. 敌人伤害归零；队友伤害转为复活条损失（倍率 `1/(n-1)`）。
4. 单体攻击/毒/灾厄牌可以指向倒地队友（`CardTargetPatch`），药水同理（`PotionTargetPatch`）。
5. 复活条打空后复活：补血到条上限、摸 5 张、恢复行动；下一次条上限按 `1/2^n` 降低。
6. 每回合开始衰减（`cap*75%`）、倒地者回合自动跳过。

## 2. TestPilot 现有能力对照

| 需求 | TestPilot 现状 | 结论 |
|---|---|---|
| 双开联机（host/join、测试档案） | `Start-TestCopy`/`Set-ModEnabled` 已有 2/3/4 人脚本经验 | ✅（战斗内未实跑） |
| 手牌读数（名称/费用/目标/文字/数值/可出原因） | `state`/`look` 的 `hand` 已全量 | ✅ |
| 自己/队友 HP、格挡、状态层数 | `state.combat.players` 每人 `hp/maxHp/block/powers` | ✅ |
| 自定义 Power 数值（复活条） | `powers` 现在会反射输出公开数值属性（如 `BarCurrent/BarMax`） | ⚠️ 依赖属性是 public；建议再走 `Api.RegisterState` |
| 敌人意图/数值 | `intents`（damage/hits + 数值属性） | ✅ |
| 牌指向倒地队友 | `play_card {"handIndex":x,"ally":1}`，已放开 `AnyEnemy+ally` 并做 `CanPlayTargeting` 校验 | ✅ 未实测 |
| 药水指倒地队友 | `potion` 对 `AnyEnemy` 也会尝试 ally 目标（配合 Patch） | ✅ 未实测 |
| 回合同步 | `wait_for my_turn/turn_ended`、`end_turn`（多人需全员结束） | ⚠️ 双人未实测 |
| 复活后的摸牌/行动恢复 | 可通过 `state` 手牌数、`side` 观察 | ✅（需断言） |
| 断言/回归 | 通用 `scenarios\combat-smoke.ps1`；`assert\` 库为空 | ❌ 需补 |
| 测试期 mod 依赖 | bridge 只在测试时安装，正常游玩不注册 | ✅ 见下 |

## 3. 缺口与建议（按优先级）

1. **C4 双人战斗实测（最高优先）**
   - 首轮（2026-12-12）已跑通：双开、倒地、HP 锁 1、紫条、`play_card ally` 打倒地队友；
   - 第二轮（2026-12-13）复活流程、额外回合、禁塞牌、衰减均 PASS；
   - 剩余：J2 断线重连、4 人局、主机权威压力。
2. **复活条数值的稳定暴露**
   - 已补：`state.modStates` / `query states` 可读 `Api.RegisterState`；`powers` 也会输出公开布尔属性（`IsDowned`）。
   - 仍建议 TeamRevive 注册 `RegisterState("TeamRevive", ...)` 输出 `{downed, barCur, barMax, count}`，比反射稳定。
3. **给测试上 buff**
   - `power` 命令改为走网络化 `console power`，多人会同步；id 可写 `STRENGTH` 或 `STRENGTH_POWER`（自动补后缀）。
   - 早期本地模型层版本会造成联机 checksum 分叉，已废弃；队友测试时请用当前构建。
4. **额外回合读取**
   - 已补：`state.combat.playersTakingExtraTurn` 直接给出正在额外回合的玩家 netId，不必再靠手牌/能量推断。
5. **断言库**
   - 建议 `assert\` 提供：`state` 快照、字段比较（`hp`/`block`/`powers[].amount`/`barCur`）、`wait_until` 轮询。
6. **测试期依赖约定**
   - TeamRevive 测试构建引用 `Sts2Bridge.dll`；TestPilot 不常驻 `Mods`，测试时由 `Start-TestCopy` 安装、`Stop-TestCopies` 移除。
   - 正常游玩请用不引用 `Sts2Bridge` 的 release 构建，否则 bridge 不在时会加载失败。

## 4. 建议的首轮脚本（TeamRevive 侧维护）

```text
双开 → console room Monster → 让 1002 倒地（console damage 或敌人攻击）
→ state 读 1002 powers（downed/barCur/barMax/count）
→ 1001 play_card {"handIndex":x,"ally":1}（打击/毒/灾厄各一次）
→ 读 bar 变化；打空 → 读 hp/手牌/side；重复一轮验证次数递减
```

TestPilot 侧只需提供原语（已具备）：`state`、`play_card`、`potion`、`end_turn`、`wait_for`、`console`、`classify/fallback`。
