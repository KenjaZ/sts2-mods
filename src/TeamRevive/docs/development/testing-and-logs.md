# 测试与日志（TestPilot 接入）

> 本文只写 TeamRevive 自己的测试场景与断言；工具能力见 `src\TestPilot\docs\development.md`。
> 最后更新：2026-12-12

## 1. 观测口（已内置）

> 说明：`TeamReviveCode/Testing/TestPilotLink.cs` 是测试期组件，**正式版已移除**；以下为测试期记录。

`TeamReviveCode/Testing/TestPilotLink.cs` 用**反射**调用 `TestPilot.Api.RegisterState`，**不引用 `Sts2Bridge.dll`**：

- 测试期 bridge 在 → 登记状态，可用 `query {"what":"states"}` 读取；
- 正常游玩 bridge 不在 → 静默跳过，不会加载失败；
- 登记时机：`Entry.Initialize()` 一次 + 每次战斗开始重试（bridge 可能晚于本 Mod 加载）。

返回 JSON（每名玩家一条）：

```json
{"combat":true,"playerCount":2,"players":[
  {"netId":1001,"hp":80,"maxHp":80,"downed":false,"barCur":0,"barMax":0,"downs":0,"revives":0},
  {"netId":1002,"hp":1,"maxHp":80,"downed":true,"barCur":60,"barMax":60,"downs":1,"revives":0}
]}
```

字段：`downed` 是否倒地、`barCur/barMax` 复活条、`downs` 本场倒地次数、`revives` 本场复活次数。

## 2. 环境

```powershell
$env:APPDATA   # 测试档案在 %APPDATA%\SlayTheSpire2\default\<clientId>\
. 'D:\DSH Workspace\Mods\src\TestPilot\_env.ps1'
```

- bridge 只在测试期安装：`Start-TestCopy` 装、`Stop-TestCopies` 删。
- 测试档案 1001–1004 已存在，不碰真实存档。
- TeamRevive 与 RitsuLib 放在 `<游戏目录>\Mods\`；确认测试档案里 `TeamRevive`/`STS2-RitsuLib` 已启用。

## 3. 双开流程

```powershell
Start-TestCopy -ClientId 1001 -Role host
Start-TestCopy -ClientId 1002 -Role join
```

- 主菜单 → 联机 → Host/Join；或在存档界面选“继续”。
- 双方都加载 `TeamRevive` 与 `STS2-RitsuLib` 才算通过（看 `godot.log` 有无初始化日志）。

## 4. 首轮验收脚本（C4）

| 步骤 | 命令 | 期望 |
|---|---|---|
| 进战斗 | `call console {"command":"room Monster"}`（或推到战斗房） | `state.combat` 有双方 |
| 让 1002 掉血致死 | 敌人攻击 / `console` 伤害命令（实际语法以 `help` 为准） | 1002 出现 `downed=true`、`barCur=barMax=80`、`hp=1` |
| 读状态 | `call query {"what":"states"}` | 上行字段齐全，1001 为 `downed=false` |
| 打条 | `call play_card {"handIndex":0,"ally":1}` | `barCur` 减少 `floor(伤害/(n-1))`；1002 仍 `hp=1` |
| 毒/灾厄 | 用中毒/灾厄牌重复上一步 | 毒挂 `PoisonPower` 并在倒地者回合开始 tick 扣条；灾厄立即扣条、不挂 `DoomPower` |
| 打空复活 | 继续出牌 | `downed=false`、`hp=barMax`；本回合结束进入额外回合，手牌 5 张、能量重置、可行动 |
| 复活计数 | `call query {"what":"states"}` | `revives=1`；`state` 里出现 `为你而死` 计数 buff |
| 二次倒地 | 再让 1002 死一次 | `barMax` 减半（40） |
| 回合衰减 | `call end_turn` ×2 | 每次我方回合开始 `barMax = floor(cap*3/4)` |
| 截图 | `call screenshot` | 紫条 + `cur/cap` 数字（人工核对） |

## 5. 断言点（必须逐条确认）

1. 倒地者 `hp` 恒为 1；治疗/药水无法抬血。
2. 敌人攻击对倒地者无效（`hp` 不变、无伤害飘字预算）。
3. 倍率：2 人局 100%、3 人局 50%（`floor`）。
4. 复活条只由“单体指定”牌削减；全体/随机牌不能指到倒地队友（`play_card` 会被拒绝）。
5. 复活后：`hp=barMax`、手牌 5 张、可立即行动、消耗堆不回。
6. 衰减：`cap` 每回合按 `*3/4` 取整；开关“下限 1”关闭时降到 0 会真死。
7. 防死锁：两人先后倒地 → 后一个真死，前一个在下一个我方回合转真死。

## 6. 日志

> 正式版已删除独立战斗日志与逐回合诊断日志；以下为测试期记录。

```text
%APPDATA%\SlayTheSpire2\logs\godot.log
```

关键字：`[TeamRevive] initialized`、`state registered`、`downed:`、`bar drain`、`bar decay`、`revived at`、`real death`、`card_blocked`、`extra_turn`。

## 7. 已知注意

- `play_card` 会先校验 `CanPlayTargeting(target)`；我们的 `CardTargetPatch` 打在 `CardModel.IsValidTarget` 上，链路上是通的，且首轮实测通过。
- 药水**故意不放开**（v1 严格区分），`potion` 指向倒地队友应被拒绝，这是预期行为。
- 测试期若 `downed` 一直 false，先看日志有没有 `state registered` 和 `downed:`——大概率是守卫 Power 没挂上（architecture.md R2）。

## 9. 待专门测试的场景（记录，勿丢）

- **塞牌类怪物对倒地队友的影响**：有些怪物会把状态牌/诅咒塞进玩家牌堆（如把「伤口」「晕眩」塞入手牌/抽牌堆）。
  需要专门验证：倒地队友是否会被塞牌、塞进去的牌在复活后如何处理、塞牌动画/目标选择会不会报错。
  测试建议：先用 `console fight <ENCOUNTER_ID>` 指定带塞牌机制的怪，再倒地队友，观察其牌堆与手牌。
- **指定怪物**：`console fight <ENCOUNTER_ID>` 可以直接进指定遭遇；`console dump` 会把全部 Model ID 打到日志里
  （搜 `ENCOUNTER.`），`bestiary` 可以看图鉴。测试优先选不会塞牌的怪（如 `SEAPUNK`），避免干扰。

## 8. 首轮实测的操作要点（2026-12-12）

- **产物归档**：按 TestPilot `out\README.md` 规范，结果放 `src\TestPilot\out\TeamRevive\<日期>-<标签>\`（README + plan + 截图 + 快照），永久保留。
- **多开**：用 `scripts\start-test-pair.ps1`（host 起完后等 22 秒再起 join；bridge 已在时跳过安装）。
- **不要用 `console godmode` 做联机测试**：它只作用于主机，会让 checksum 不一致并把队友踢下线（run2 已复现，诊断包见 `logs\ritsulib_state_divergence_*.zip`）。
- `console damage <值> <索引>` 有效：`0`=主机、`1`=队友、敌人排在后面；`console kill <索引>` 对玩家无效。
- CLI 内联 JSON 会被 PowerShell 吃引号（含空格必失败）。**一律用 plan 文件**；简单无空格 JSON 用 `{\"k\":\"v\"}` 转义。
- `query {"what":"states"}` 现在可读（返回 `modStates`，含本 Mod 的 `downed/barCur/barMax/downs/revives`）。
- 双开进战斗路径：多人菜单 → 放弃旧存档（两次确认）→ 创建 → 标准模式 → 双端 Confirm → 自动开局（首层事件房）→ `console room Monster`。
- 事件房可以直接 `console room Monster` 跳过，不需要点选项。

## 10. 2026-12-13 双人实测结果

- **濒死塞牌**：PASS（MechaKnight → 手牌）。4 张 BURN 全部 `card_blocked`；1002 手牌/抽牌/弃牌堆无 BURN，1001 正常获得 4 张 BURN。
- **额外回合**：PASS。两次复活均进入额外回合；1002 手牌 5、能量 3、可出牌（打出打击，敌人 704→698）；隐藏 `ReviveExtraTurnPower` 无图标。
- **复活/衰减**：PASS。复活血量 = 条上限（80/30），二次倒地条 40、衰减 40→30，revives 1→2。
- 证据：`src/TestPilot/out/TeamRevive/2026-12-13-revive-flow/`。
- **环境限制**：`console power STRENGTH/INTANGIBLE/DEXTERITY` 返回 enqueued 但 `state` 无变化，100 力量/无实体未施加；本轮用 3 张 Bludgeon（32×3）+ `console block 999` 代替。CombatLog 两副本共用路径导致交错/截断，第一轮 `revive`/`extra_turn` 行缺失。
- **第二轮（N1/N8/F1-F4）**：N1 ❌（`FEAR` 可指向倒地者但被吞）、N8 ✅（琥珀香不叠加）、F1-F4 ✅（毒/灾厄扣条、2 人卡面=扣减）；证据 `out/TeamRevive/2026-12-13-n1-n8-f1-f4/`。
- **联机加 Power 口径**：`console power <MODEL_ID>`（`STRENGTH_POWER`/`DOOM_POWER` 等）网络同步；TestPilot `power` 命令只改本地，联机会 divergence，不要用于多人。
- **白名单轮（2026-12-13）**：`FEAR` 被拒绝；`BODY_SLAM` -10、`NO_ESCAPE` -10、`BYRD_SWOOP` -14、`DEADLY_POISON` -5、`POISONED_STAB` -9、`BLIGHT_STRIKE` -9（派生灾厄 0）、`REAPER_FORM`+打击 -6（派生灾厄 0）；Osty `POKE` 白名单前条 0、白名单后拒绝。证据 `out/TeamRevive/2026-12-13-whitelist/`。
- **派生灾厄轮（2026-12-13）**：`BlightStrike` 80→62（-18）、`ReaperForm`+打击 62→50（-12）；中间版伤害数字 9/6。证据 `out/TeamRevive/2026-12-13-deriv-doom/`。
- **总扣条数字轮（2026-12-13）**：伤害数字改为累计总扣条，`BlightStrike` 显示 18、`ReaperForm`+打击显示 12；证据 `out/TeamRevive/2026-12-13-total-number/`。
- **左上角 HUD/Osty 轮（2026-12-13）**：左上角紫条 80/80→62/80 同步；Osty `POKE` 60→54（-6），伤害数字 6；证据 `out/TeamRevive/2026-12-13-ui-osty/`。
- **F6/E 组轮（2026-12-13）**：F6 咬人卷轴对 1002 MaxHp 无影响；E2/E5 首次倒地不消耗蜥蜴尾巴/妖精瓶；E3 `console win` 后 1002 hp7（1+燃烧之血）。证据 `out/TeamRevive/2026-12-13-ef6/`。
- **A12 3/4 人轮（2026-12-13，历史）**：3 人毒 aim5/实际2、灾厄 aim66/实际33；4 人毒 aim5/实际1、灾厄 aim66/实际22；攻击牌缩放仍通过。后续毒/灾厄改版决定直接不缩放，本记录仅作历史，现行见下条。
- **毒/灾厄改版轮（2026-12-13）**：直接毒/灾厄不缩放；毒原生 tick 扣条；毒打空正常复活并清除毒/灾厄；触媒不额外触发；攻击附带灾厄=攻击值。证据 `out/TeamRevive/2026-12-13-poison-rework/`。
- **E1/J3（用户联机）**：E1 妖精瓶优先✅；J3 客机本地表现一致✅。
- **F5（用户确认）**：F5 包含 F7/F9/F11，视为通过；F8 代码判定。
- **H1/H3/H4（2026-12-13）**：Myte 对 1002 塞 2 张 TOXIC 全部 `card_blocked`，1001 正常获得；动画/回合正常；`TUTOR` 选中 STRIKE 后 `card_blocked`，未进手牌、未卡回合。证据 `out/TeamRevive/2026-12-13-h1-h3-h4/`。
- **JMC 设置参数（2026-12-13）**：Decay=0 不衰减；MultiplayerScaling=false 时 3 人 Strike 6 点扣 6；RevivePenalty=0 时第二次倒地仍 80/80。修复 `ModRegistry.Register` 必须立即完成（false），否则 Config 特性不会被扫描。证据 `out/TeamRevive/2026-12-13-settings/`。
