# 交接与状态

## ⚠️ 当前状态：方案 3 已整体回退（2026-12-13）

**重要：不要再直接照抄“方案 3”的改法。** 我们已经试过并回退：

- 尝试内容：倒地时清空手牌（直接操作 CardPile + NPlayerHand.Remove）、用 `TryUndoReadyToEndTurn` 恢复行动权、复活时挂 `ExtraTurnPower` 并手动改牌堆。
- **注意**：2026-12-13 的新实现仍然用 `CardPileCmd.Add` 拦截和隐藏的 `ReviveExtraTurnPower`，但不再直接改手牌/牌堆、不再 `TryUndoReadyToEndTurn`；失败的是“直接改状态 + 撤销 ready”的组合，不是这两个入口本身。
- 实测结果（2 人联机，机甲骑士）：
  - 客机自己视角显示 `0/80` HP、看不到复活条；主机视角也误判客机死亡；
  - 复活流程两端不一致，最后 `hp=0` 直接真死；
  - 期间还出现过抽牌堆/弃牌堆被掏空。
- 结论：**这些“直接改状态”的做法在联机下不可靠，必须先做主机权威同步**，客机只做渲染，不要两端各自算/各自改。
- 回退后行为（2026-12-13 双人实测通过）：
  - 倒地只锁血：`hp=1`、清格挡、清 doom、杀宠物、自动 ready、加「濒死」标记；
  - 不动手牌、不动牌堆；手牌由原版回合结束流程清入弃牌堆；
  - 复活：治疗到条上限、清 doom、移除标记；**复活时挂隐藏的 `ReviveExtraTurnPower`**，由原版在玩家回合结束时开启额外回合（无额外回合图标）；
  - 濒死期间用 `CardInsertBlockPatch` 拦新牌/进手牌（2026-12-13 双人验证：MechaKnight 的 4 张 BURN 全部拦住）。

## 下一位接手请先做

1. **剩余测试**：E4（定义待确认）、F16、J2 断线重连；F5/H 组已通过。
2. **主机权威同步濒死状态**：本局 2 人未出现 divergence，但断线/4 人仍建议补全量 resync；客机只显示，不自行计算。
3. 左上角多人 HUD 的紫色复活条已同步（`UiRefresh` 调用 `NMultiplayerPlayerState.RefreshValues`）。
4. 毒 tick/复活/额外回合已实测；灾厄即时扣条仍用 `TaskHelper`，F16 非毒无来源伤害待验证。

## 日志

正式版**不写独立战斗日志**：测试期的 `Diagnostics/CombatLog.cs` 已删除，`bar drain / decay / preview / revive / card_blocked` 等逐回合日志也已移除。只保留启动/设置注册和异常路径的少量 `[TeamRevive]` 日志，避免玩家侧持续产日志。
- 2026-12-12 起生效；2026-12-13 最终发布包：`dist\TeamRevive-v0.1.0.zip`（正式版）；旧日期包和备份已清理。

> 最后更新：2026-12-13

## 当前状态

**v0.1.0：2026-12-13 正式版已部署，并通过 2/3/4 人 TestPilot + Steam 联机实测（N5/N6/N7/A11/N8/F1-F4、毒/灾厄改版、JMC 参数；N1 白名单已修）。**

- 工程骨架：官方 RitsuLib Mod 模板结构（`TeamReviveCode/` + 项目根 `localization/`）。
- 产物：游戏目录已更新为 47,104 B DLL（正式构建，SHA256 `D0FE1BE1…`）+ 5,004 B PCK；正式包已移除 TestPilot 测试桥、独立战斗日志和逐回合诊断日志；Git 已接管版本备份，旧 `backups/` 已清理。
- 编译/部署：2026-12-13 0 warning / 0 error；已部署；2/3/4 人实测记录见 `src/TestPilot/out/TeamRevive/2026-12-13-revive-flow/`、`2026-12-13-n1-n8-f1-f4/`、`2026-12-13-whitelist/`、`2026-12-13-deriv-doom/`、`2026-12-13-total-number/`、`2026-12-13-ui-osty/`、`2026-12-13-ef6/`、`2026-12-13-poison-rework/`、`2026-12-13-h1-h3-h4/`。
- 防死锁：场上没有可救援的存活队友时，倒地者会在下个我方回合开始转为真死，交给原版判负。

## 已实现（对应架构文档 M0/M1 的一部分）

| 模块 | 内容 |
|---|---|
| `Downed/DownedPower` | 死亡拦截、复活条状态、敌伤归零、队友伤害转条、HP 锁 1、灾厄即时扣条、毒原生叠层/tick 扣条、禁止出牌/抽牌、自动跳过、衰减 |
| `Downed/ReviveCountPower` | 复活次数 buff（图标借用“为你而死”） |
| `Downed/DownedService` | 战斗开始/进场挂守卫、倒地流程（杀宠物、清灾厄）、扣条、衰减、复活（治疗 + 清毒/灾厄 + `ReviveExtraTurnPower` 额外回合）、真死分支 |
| `Downed/DownedRules` | 倍率 `1/(n-1)`（可开关）、复活惩罚 `(1-p)^n`（可配）、衰减可配、整数取整 |
| `Patches/CardTargetPatch` | 允许单体牌（`AnyEnemy`）指向倒地队友 |
| `Patches/CardInsertBlockPatch` | 濒死期间拦截新生成牌/跨玩家转移/进手牌；保留同堆移动与已有牌 Exhaust |
| `Patches/HealthBarPatch` | 紫色复活条 + `当前/上限` 数字 + 隐藏毒/灾厄叠色 |
| 本地化 | `localization/{zhs,eng}/team_revive_ui.json`（表名 `team_revive_ui`） |

## 已知缺口 / 待验证

1. F16：非毒、无来源 `Unblockable+Unpowered` 伤害是否被毒 tick 分支误判。
2. 联机 resync 消息（本局 2/3/4 人无 divergence；断线重连未兜底）。
3. 倒地者“可被选中”的高亮沿用原生表现，未做额外描边。
4. 敌人 AoE 命中倒地者可能显示 0 伤害飘字（观感问题，未优化）。
5. `res://powers/die_for_you.png` 图标路径待验证（错了只影响图标，不影响机制）。
6. JMC 设置项已注册：衰减 0–100、多人伤害缩放开关、复活惩罚 0–100；注册用立即完成模式，否则 Config 特性不会被扫描。
7. 正式版已移除 TestPilot 状态桥（`Testing/TestPilotLink`），正式 DLL 不再包含测试对接代码。

## 下一步

1. 毒/灾厄新规则已落地；F16 非毒无来源伤害仍需单独验证。
2. 毒/灾厄改版已通过：直接毒/灾厄不缩放，毒原生 tick 扣条，复活清毒/灾厄；攻击附带灾厄=攻击值。F16 的误判风险待验证。
3. 主机权威同步 / 断线 resync（J2）；2 人 clean round 未出现 divergence。

## 测试结果归档

按 TestPilot 规范放在 `src\TestPilot\out\TeamRevive\<日期>-<标签>\`（永久保留）：

- `2026-12-12-c4-run1\`：首轮，发现扣条翻倍（已修）。
- `2026-12-12-c4-run2\`：godmode 导致不同步（测试方法问题，非本项目 bug）。
- `2026-12-12-c4-run3\`：验证扣条=6、衰减 70→52→39→29→21→15→11、敌人意图正常；复活/下限未跑完。
- `2026-12-13-revive-flow\`：2 人 MechaKnight；4 张 BURN 全拦截、两次复活均进入额外回合、无额外回合图标、无 divergence。PASS。
- `2026-12-13-n1-n8-f1-f4\`：N1 ❌（白名单前 FEAR 仍可指向）、N8 ✅（琥珀香不叠加）、F1-F4 ✅（毒/灾厄扣条与卡面一致，2 人）。
- `2026-12-13-whitelist\`：N1 ✅（FEAR 被拒绝；BodySlam/NoEscape/ByrdSwoop/毒牌仍可打出）、Osty `POKE` 排除、数值验证。
- `2026-12-13-osty-byrd-value\`：Osty/ByrdSwoop 与 BodySlam/NoEscape/毒刺击/荒疫打击/死神形态的当前数值预测试。
- `2026-12-13-deriv-doom\`：荒疫打击 -18、死神形态+打击 -12；中间版救援伤害数字 9/6；1001/1002 无 divergence。
- `2026-12-13-total-number\`：伤害数字改为总扣条 18/12；1001/1002 无 divergence。
- `2026-12-13-ui-osty\`：左上角紫条 80/80→62/80 同步；Osty `POKE` 60→54（-6），伤害数字 6；无 divergence。
- `2026-12-13-ef6\`：F6 咬人卷轴（1002 MaxHp 80 不变）；E2/E5 首次倒地不消耗蜥蜴尾巴/妖精瓶；E3 战后 1002 hp7（1+燃烧之血6）。
- `2026-12-13-a12\`：旧 A12 记录（3/4 人毒/灾厄卡面 5/66，实际按 2/33、1/22 扣条）；毒/灾厄改版后“直接不缩放”已取代该要求，旧 A12 仅作历史记录。
- `2026-12-13-poison-rework\`：毒/灾厄改版 U1–U7/U9 通过；直接 5/66 不缩放，毒 tick 扣条，复活清毒，触媒不额外触发；U8 未测。
- `2026-12-13-h1-h3-h4\`：Myte 的 2 张 TOXIC 对 1002 全部 `card_blocked`；H3 回合不卡；`TUTOR` 选牌后同样被拦截。

双开脚本：`scripts\start-test-pair.ps1`（只在 bridge 缺失时安装，避免重复安装把 bridge 弄坏）。

## 本轮修复（2026-12-12）

1. 扣条翻倍 → 改到 `AfterDamageReceived` 用 `IntendedHpLoss` 单次结算（实测 6）。
2. 倒地队友看到怪物意图为 0 → 去掉 `ModifyDamageMultiplicative` 归零，只在 HP 损失处拦（实测 attack 13）。
3. 「濒死」图标不显示 → 守卫 Power 是战斗开始时隐藏挂上的，图标容器不会补建；改为倒地时额外挂一个 **Buff 类型**的 `DownedMarkerPower`（玩家 Debuff 图标不渲染在血条下方）。
4. 倒地没有姿势 → 倒地时触发 `Dead` 动画；复活由显式 `StartReviveAnim()` 站起。
5. 复活文案：倒地 buff「濒死」、复活计数 buff「复活」（改 JSON 后必须重新导出 pck 才生效）。
6. **复活导致联机不同步（checksum 42）** → 根因是 `TaskHelper.RunSafely(ReviveAsync(...))` 异步执行，两端触发时机不确定；改为在 `AfterDamageReceived` 里 `await DrainAsync → await ReviveAsync`。实测复活前后 `State divergence` 计数 0→0。

## 本轮修复（2026-12-13）

1. **濒死禁塞牌**：新增 `Patches/CardInsertBlockPatch.cs`，prefix `CardPileCmd.Add`；濒死玩家收到新生成牌、跨玩家转移、或任何进手牌的牌时返回 `success=false`，不加入牌堆。允许同一玩家牌堆间移动（回合结束手牌进弃牌堆）和已有牌的 Exhaust，避免误烧自己的牌。
2. **复活额外回合**：`ReviveAsync` 在治疗/计数后 `PowerCmd.Apply<ReviveExtraTurnPower>(..., 1)`（自定义隐藏 Power，复刻 `ExtraTurnPower`）；由原版 `SwitchFromPlayerToEnemySide` 的 `ShouldTakeExtraTurn` 在玩家回合结束时开启额外回合，`StartTurn` 会清 ready、正常发 5 张并重置能量。不再使用 `TryUndoReadyToEndTurn`，也不使用 PaelsEye 的 `BeforeSideTurnEndEarly` 烧牌逻辑。
3. **清理**：删除回退残留的 `RestoreAction` / `RedrawHandAsync`；修复 `DownedService` 的乱码注释与被吞掉的 `Entry.TryRegisterJmcModLib` 调用。
4. **状态**：已编译 0 warning / 0 error，已部署；2026-12-13 2/3/4 人实测 N5/N6/N7/A11/N8/F1-F4、F5/F6、E1/E2/E3/E5、H1–H5、毒/灾厄改版均通过；N1 白名单已修；Osty `POKE` -6；详见 `out/TeamRevive/2026-12-13-revive-flow/`、`2026-12-13-n1-n8-f1-f4/`、`2026-12-13-whitelist/`、`2026-12-13-deriv-doom/`、`2026-12-13-total-number/`、`2026-12-13-ui-osty/`、`2026-12-13-poison-rework/`、`2026-12-13-h1-h3-h4/`。

## 测试结果

**验收结果只记录在 [test-plan.md](test-plan.md)**（含状态图例与依据），这里只留环境与未完成项。

当前未完成：E4（定义待确认：Buffer/Intangible/幸运补药）、F16（非毒无来源伤害误判风险）、J2 重连。

## 测试环境（2026-12-12 起）

改用 TestPilot 的统一多开脚本，避免“全屏客户端 / 新玩家提示 / 误启用其他 mod”：

```powershell
. 'D:\DSH Workspace\Mods\src\TestPilot\_env.ps1'
powershell -File src\TestPilot\scripts\multiclient.ps1 -Action prepare
powershell -File src\TestPilot\scripts\multiclient.ps1 -Action mods -DisableMods SpireAdvisor -EnableMods TeamRevive,STS2-RitsuLib
powershell -File src\TestPilot\scripts\multiclient.ps1 -Action start
powershell -File src\TestPilot\scripts\multiclient.ps1 -Action stop
```

要点：`--clientId` 必带、档案用 `modded\profile1\saves`、各副本 mod 列表必须完全一致。

## 规程

- 每次改功能：更新文档（玩法/架构/测试计划）→ 重新编译 → **重新部署 DLL 和（若改文案/资源）pck** → 再启动验证。
- 只部署 DLL 不会更新文案；改 `localization/*.json` 必须重导 pck。
- 验收结果写 test-plan.md，不写 handoff。
## 工坊发布（2026-12-13）

- 工坊条目：`3855579090`（https://steamcommunity.com/sharedfiles/filedetails/?id=3855579090）
- 标题：战斗复活 TeamRevive；可见性：public；标签：无（按作者要求留空）
- 语言：schinese + english 两个版本，标题与描述都填同一份双语文案（中文在前、英文在后，3,040 字符）
- 描述来源：`docs/release/workshop-description.bilingual.bbcode.txt`
- 发布产物（2026-12-13 21:51 重传后）：`TeamRevive.dll` 47,104 B
  （SHA256 `D0FE1BE17109CC7014532387E5E23CFAC3B2B7315A5428A730F735662424EA37`）、
  `TeamRevive.pck` 5,004 B（SHA256 `DA3C2E6452793008B51330F905DA1DE703D23C70469F1E9AE20620B2A9D1AA86`）、
  manifest 619 B；合计 52,727 B，与工坊 `file_size` 一致
- 重传原因：初版误带测试脚手架（`TestPilotLink`）与调试日志；重传构建已无
  `TestPilot` / `CombatLog` / `TestCheats` / `TeamRevive.Testing` 残留
- 发布工作区：`src\ModUpload\TeamRevive\`（`mod_id.txt`、`uploaded_content.txt` 已保存）
- 多语言由 `src\ModUpload\langfix` 补写（官方上传器默认只写 english 槽位）；
  更新内容后要重新跑一次 langfix，否则不会覆盖已有多语言文案
- 待办：等待审核结果；`ModUploader status` 当前仍报 review 服务不可达
