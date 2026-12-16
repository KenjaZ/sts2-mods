# 交接状态

最后更新：2026-12-16

---

## 1. 当前状态

**阶段 0 + 阶段 1（T01–T10）已在游戏内验证；2026-12-15 又改了 3 处 + **阶段 2（T11–T15）全部代码写完**（寄生脐带、诡异脐带完整版、癫狂回响、疑团碎屑地图+补偿；表现上按原版只保留触发 Flash / 癫狂回响的 Active 脉冲，去掉了拾取时的额外 Flash）。同日**寄生脐带再改版**：去虚无、失去 3 点生命值（不再是生命上限）、触发后自身假升级（参考 `Wither`，+3/级、无上限、每战新发从 0 级）。**2026-12-15 第一轮用例测试（r1）已完成**：事件流程/美术、C（C1–C5）、D（D1–D4/D7）、E（E1–E13）通过。**2026-12-15 晚：阶段 3 代码写完（T16 超引力核心、T17 盲目之种·数值、T18 盲目之种·意图）**；同时按用户要求补了事件选项/遗物描述的 BBCode 高亮（`[purple]噬灭[/purple]`、`[gold]`、`[blue]`），并让异形构造体选牌复用 `MummifiedHand` 的优先级（优先当前真需要能量、非 X 费的牌；只影响能量）。**2026-12-15 晚第二轮（r2）完成了 F 组测试**：F 组剩余全部项通过（诡异脐带/寄生脐带：每战加牌、预览/Flash、无复制、失去生命值、假升级 +1→+2→+3、+1/+2 升级图、力量计数跨战/读档、tooltip 等）；证据 `out\DevouringVoid\2026-12-15-f`。**r2 续：G 组测试**：G2–G7、G10–G13 通过（首次卡牌抽牌 +2、费用随机 0–3、正常抽牌/非卡牌抽不触发、每回合一次、手牌上限、Offering 抽 3 只触发一次、战后复位）；G1（Active 脉冲）与 G8（Normal 视觉）桥接读不到 Status、截图差分 0（G1 待用户实机看；G8 由 G6/G7 行为佐证）；G9 可选未测；G14 多人 ⏸；证据 `out\DevouringVoid\2026-12-15-g`。**r2 续：H 组测试**：H1–H4、H6–H11、H14 通过（疑团碎屑改地图/旅行/存读档/休息与升级二选一/升级边界/皇家枕头已测；H9 头顶 Flash 未截图）；H5 多人 ⏸；H12/H13/H15 🧠；证据 `out\DevouringVoid\2026-12-15-h`；act 3 先古按地图种子 25% 出现，本测试靠**重开新局 reroll** 4 次命中噬灭虚空。**遗物 outline 改黑边**：9 张 `images/relics/*_outline.png` 已由纯白剪影改纯黑（alpha 不变；白版备份 `docs/art/backups/20261215_outline_white/`），重导 pck（21:06:42），遗物栏实测无白衬底。**遗物 flavor**：9 件遗物在 `zhs/relics.json`、`eng/relics.json` 补了 `*.flavor: ""` 占位并重新导出部署（PCK 20:55:54），文案待用户提供。**r2 续：I/J 组测试**：I1–I7、I9–I10 通过（I8 上限 20 未达，🧠；I10 顺序由代码保证）；J1–J7、J9–J10 通过；J8 多人 ⏸；证据 `out\DevouringVoid\2026-12-15-ij`。**新房间背景**（暖粉橙光 新1，2048×1152）已重新导入并导出 pck（22:01:53），在噬灭虚空事件中确认显示。**仍未测：B 组、高亮/选牌回归**。下一步 = 这些 + G1 实机；ACDE 剩余交用户实机。**2026-12-16 平衡改动与补测**：死光改为技能牌；噬灭之触只附魔攻击/技能；盲目之种追加免疫脆弱/易伤；寄生脐带升级上限 +2；疑团碎屑 + 小邮箱联动。已测（`out\DevouringVoid\2026-12-16-balance`）：上述改动全部通过（B1/B3/B10、E3/E15、F21/F22/F24/F25、H16、J6/J9）；H16 发现：小邮箱的 2 瓶药水出现在**单独的「搜刮！」奖励界面**（先于正常战斗战利品，不并入同一列表）。**2026-12-16 第二批（未实机；按要求不启动游戏）**：旧日胞衣 15 最大生命 + 开战 4 再生；异形构造体 0 费持续本场战斗；超引力核心击杀或击破格挡触发（同一牌对同一敌人的破盾+击杀只触发一次）。已编译并部署（DLL 18:37:31 / PCK 18:37:44），尚未进游戏验证。**

| 项 | 状态 |
|---|---|
| 目录与工程文件 | ✅ `<WORKSPACE>\src\AncientEventMod1_DevouringVoid` |
| 构建验证 | ✅ `dotnet build` 0 error；DLL + PCK 产出并部署到游戏 `Mods\DevouringVoid` |
| 玩法规格 | ✅ `docs/gameplay/current-design.md`（已定稿） |
| 技术映射 | ✅ `docs/development/architecture.md`（含 8 条风险） |
| 术语表 | ✅ `docs/localization/glossary.md` |
| 美术清单 | ✅ `docs/development/ui-and-assets.md`（17 必需 + 1 可选，含房间背景） |
| 策划图 | ✅ `docs/art/design_sheet_devouring_void.png`（+ 生成脚本） |
| 开发任务表 | ✅ `docs/development/implementation-plan.md`（T01–T22，从简单到难） |
| 测试用例 | ✅ `docs/development/test-plan.md`（A–N 分组；F/G/H/I/J 已测；B 组其余等仍待测；2026-12-16 平衡改动已补测） |
| 美术生成说明书 | ✅ `docs/art/asset-generation-brief.md`（**只写硬规格，不写内容指导**；含房间背景） |
| 美术资源 | 17/18：`images/bg_devouring_void.png` = 用户提供的 **2048×1152**（16:9；2026-12-15 换为用户第 3 批候选中的「新 1」暖粉橙光版，上一版备份在 `docs/art/backups/20261215_bg_replace/`，更早 1024 版在 `docs/art/backups/20261214_bg_1024/`）；地图节点图标本体 + 描边已定稿（278×278）；历史记录图标本体 + 描边已定稿（88×88，MiniMax 生成，白底转 alpha + 生成对位白描边）；两张卡面已定稿（`death_ray.png` 512×720 先古卡、`umbilical_parasite.png` 512×389 普通状态卡，均为用户提供 GPT 图裁切）；**寄生脐带升级图 2 张**（`umbilical_parasite_1.png` / `umbilical_parasite_2.png`，512×389；2026-12-15 晚用户提供 768×1024 源图裁切，+2 为上限；源图备份在 `docs/art/backups/20261215_umbilical_upgrade/`）；附魔图标已定稿（`images/enchantments/devour.png`，256×256）；9 张遗物图标全部定稿（均为用户提供 GPT 图：去白底转 alpha + 缩放到 256×256，**无内置描边**；2026-12-15 晚按用户要求去除原先的 `#5A5C62` 深灰描边，并各配由新主图生成的 `_outline.png` **纯黑轮廓**；旧主图/轮廓备份在 `docs/art/backups/20261215_relics_before_outline_removal/`，轮廓白版备份在 `docs/art/backups/20261215_outline_white/`）；仅剩可选 Mod 封面 `images/mod_image.png` 未产出；提示词记录见 `docs/art/prompts.md`（各轮候选/旧版备份在 `docs/art/backups/`）。⚠ 房间背景与 9 张遗物主图/轮廓已重新导入并导出 pck（2026-12-15） |
| `DevouringVoidCode/` | ✅ 阶段 0+1 + **阶段 2–3（F/G/H/I/J 已测）**：先古事件（3 组各抽 1）、旧日胞衣 / 噬灭之触（**2026-12-16 只附魔攻击/技能**）/ 异形构造体（2026-12-15 晚选牌优先级对齐 `MummifiedHand`）/ 极聚化能量 / 死光（**2026-12-16 改为技能牌**）/ 噬灭附魔 / 诡异脐带（每战加寄生脐带 + `[SavedProperty] StrengthStacks` + 开战重挂力量）/ 寄生脐带（**改版：无虚无；回合末失去 3 点生命值、+1 力量、然后假升级 `Wither` 式（+3/级、2026-12-16 上限 +2、标题 +N、每战新发 0 级）；2026-12-15 晚删除复制效果、升级卡图 0/+1/+2 换图**）/ 癫狂回响 / 疑团碎屑。死光 `BeforeHandDraw`（最左）+ 保留/消耗 + 升级版（2/3 张）；卡牌改用 **`ParasiticUmbilical` / `PARASITIC_UMBILICAL` / 寄生脐带 / Parasitic Umbilical**。**阶段 3 代码（2026-12-15 晚）**：超引力核心（击杀入队 dupe → `AfterCardPlayedLate` 循环 `AutoPlay`，本场上限 20，入队 Flash）；盲目之种（`Integration/BlindSeedPatches.cs`：玩家攻击加 `Unblockable`、意图换 `UnknownIntent` 并屏蔽 hover（含 `Creature.HoverTips`）、`TryModifyPowerAmountReceived` 归零 Weak/Frail/Vulnerable + Flash（**2026-12-16 扩展脆弱/易伤**））。**全部玩法已写完；2026-12-16 平衡改动补测完成（第二批：旧日胞衣 15/再生4、异形构造体本场、超引力核心击杀或破格挡，未实机）；B 组其余等仍待测** |
| 本地化 JSON | ✅ 中英各 4 张表，位于 `DevouringVoid/localization/{zhs,eng}/`（pck 内 `res://DevouringVoid/localization/...`） |
| 占位美术 | ✅ 所有必需美术已用正式图（背景、地图节点、历史头像、9 件遗物图标、两张卡面、附魔图标）；仅可选的 Mod 封面未产出（宣传图/封面**预览**在 `docs/art/promo/`，未导入；2026-12-16 平衡改动后待重出） |
| 进游戏验证 | ✅ 阶段 0（`out\DevouringVoid\2026-12-14-stage0`）；✅ 阶段 1（`out\DevouringVoid\2026-12-14-stage1`）；✅ 美术接入（`out\DevouringVoid\2026-12-14-art`）；✅ **r1**（`out\DevouringVoid\2026-12-15-r1`）：事件流程/美术、C/D/E 未测项。**2026-12-15 晚补充**：C6/C7/D6 按用户要求删除；A/C/D/E 剩余（A6–A9/A12、D5、E14）交用户实机；D7/E5 X 费已定（X 费不受免费影响是正常的）。测试档已从 Steam **modded** 当前进度重新复制（schema 27、65 epochs、62 revealed；无待揭示）；singleplayer/multiclient 已改为优先源 `steam\<id>\modded\profile1\saves`。 |
| 进游戏验证（r2） | ✅ **F 组**（`out\DevouringVoid\2026-12-15-f`）：F1/F2/F4/F5/F6/F12/F13/F14/F18/F19/F20/F21/F22/F24/F25/F26 通过（F3/F7/F8/F9/F15/F17/F23 已删不测）。✅ **G 组**（`out\DevouringVoid\2026-12-15-g`）：G2–G7/G10–G13 通过；G1 脉冲 👤 待实机；G8 🧠；G9 可选未测；G14 ⏸。✅ **H 组**（`out\DevouringVoid\2026-12-15-h`）：H1–H4、H6–H11、H14 通过；H5 ⏸；H12/H13/H15 🧠。✅ **I/J 组**（`out\DevouringVoid\2026-12-15-ij`）：I1–I7/I9–I10 通过（I8 上限 🧠）；J1–J7/J9–J10 通过；J8 ⏸。**发现**：遗物 inspect 缺 `flavor`（已补空串占位，文案待用户）；遗物 `_outline.png` 纯白导致白衬底 → 已全改纯黑（实测无白边）；新房间背景已重导并确认显示。**2026-12-16 补测**（`out\DevouringVoid\2026-12-16-balance`）：死光技能牌、噬灭之触只附魔攻击/技能、盲目之种免疫虚弱/脆弱/易伤、脐带上限 +2 通过；疑团碎屑+小邮箱联动见 H16（药水为单独「搜刮！」界面，先于正常战利品）。**2026-12-16 第二批（旧日/异形/超引力）已编码+部署但未实机（按要求不启动游戏）。** |
| 未验证 | ⬜ **B 组其余**（噬灭之触：B2/B4–B6 等）、**2026-12-16 第二批三件遗物改动**（旧日 15/再生、异形本场、超引力破盾触发；测试计划 C/D/I 对应项 🟡）、2026-12-16 之后的宣传图/封面待重出（文案与死光类型已变）、2026-12-15 晚的高亮/BBCode 与异形构造体选牌回归、**遗物 flavor 文案**（占位空串已上，文本待用户）、G1 脉冲（用户实机）、G9（可选）、I8 上限分支（🧠 代码）；**ACDE 剩余交用户实机**（A6–A9/A12、D5、E14；地图节点需进 act 3）；英文 locale、4/9 遗物图标未露面（素材在 pck）、可选封面。 |
| 背景呈现 | ✅ 定稿为"可见区域精确铺满 + 深色垫底"：TextureRect 取设计坐标 `-118.65,-111.69 → 2038.65,1101.8`，16:9 下显示整张 16:9 图（不裁），非 16:9 比例露出的边缘用 ColorRect 补；见 `event_room_fullimage.png`。已放弃照抄原版过扫描（会裁掉四周约 16%） |
| 美术接入验证 | ✅ `src\TestPilot\out\DevouringVoid\2026-12-14-art\README.md`：两张卡面经 `CardAssetProfile.PortraitPath` 接入（此前为 RitsuLib 占位）后显示正常；历史头像出现在先古事件对话框、附魔图标出现在卡牌左上角；2K 背景铺满；**地图节点图标本轮没在游戏里看到**（当前局 act 3 分到原版先古，`act 3` 重跳 6 次均为同一先古） |

---

## 2. 本轮已定的决策（2026-12-14）

| 决策 | 结论 |
|---|---|
| 出现位置 | 只在 act 3，不加权，与原版三家等概率 |
| 结构 | 9 件遗物分 3 组，每组各抽 1，共 3 选项 |
| 先古名字 | 中文「噬灭虚空」，英文 **Devouring Void**，id `DEVOURING_VOID` |
| 项目命名 | 目录 `AncientEventMod1_DevouringVoid`，ModId `DevouringVoid`，显示名「先古事件mod1 虚空噬灭 / Void Devourer」 |
| 噬灭之触 | 英文 **Devouring Tentacle**（"触"= 触须，**禁止** `Touch`） |
| 附魔作用面 | 拾取时**攻击牌/技能牌**一次性（2026-12-16），跳过能力/状态/诅咒/任务/已附魔 |
| 寄生脐带（2026-12-15 改名；同日再改版；2026-12-15 晚再删复制 + 加升级图；2026-12-16 上限 +2） | **无虚无**；每次触发**失去 3 点生命值**（不是上限；每 +1 级多 3 点、**最高 +2/9 点**；到 +2 后再触发仍失去 9 点、+1 力量，但不再升级）；+1 力量；**不再复制**（2026-12-15 晚删）；**触发后自身升级**（参考 `Wither`：`MaxUpgradeLevel=0` + 假升级、标题 `+N`；卡图 0 级原图 / +1 / +2）；**每场战斗由诡异脐带新生成的从 0 级开始**；**不进牌组** |
| 旧日胞衣 | 拾取扣 **15** 最大生命；每场战斗 1 层无实体 + **4 层再生**（2026-12-16） |
| 异形构造体 | 按实际打出费用判定，变 0 费持续**本场战斗**（2026-12-16 由本回合改） |
| 极聚化能量 | 战斗开始时（抽初始手牌前，同冷光 `RadiantPearl`）2 张死光入手，排最左；死光的稀有攻击**限本角色卡池**；死光为**技能牌**（2026-12-16）、带保留/消耗、0 费；普通 2 张、升级 3 张（2026-12-15） |
| 超引力核心 | 攻击牌**击杀或击破敌人格挡**时触发（2026-12-16 扩展）；允许连锁（加连锁上限保护）；同一牌对同一敌人的破盾+击杀只触发一次 |
| 疑团碎屑 | 影响所有人（共享地图） |
| 疑团碎屑补偿 | **战后随机触发其一**：休息走 `PlayerCmd.MimicRestSiteHeal`（枕头生效）；升级随机、优先未升级牌 |
| 疑团碎屑补偿实现（2026-12-15） | **直接生效、不进奖励列表**；分支用 `RunState.Rng.Niche.NextBool()`，选牌用 `RunState.Rng.Niche`；升级优先 `CurrentUpgradeLevel == 0`，无任何可升级牌时退回休息；两分支都 `Flash()` |
| 癫狂回响 | 只统计卡牌效果抽牌；每张独立随机费，本回合 |
| 盲目之种 | 意图图标换问号（复用 `UnknownIntent`）；**攻击无视格挡 + 免疫虚弱、脆弱、易伤**（2026-12-14 改版；2026-12-16 扩免疫） |
| 寄生脐带实现（2026-12-15 改版；晚删复制） | 失去生命用 `CreatureCmd.Damage(ctx, creature, DynamicVars.HpLoss.BaseValue, Unblockable\|Unpowered\|Move, this, null)`（`HpLossVar(3m)`，描述 `{HpLoss:diff()}`）；`+1` 力量写回 `CrawlingUmbilical.StrengthStacks`（`[SavedProperty]`，显示为遗物计数），同时本场立即 `Apply<StrengthPower>(1)`；**不再复制**；最后 `FakeUpgrade()`（等级+1、`DynamicVars.HpLoss.UpgradeValueBy(3m)`）；`Title` 加 `+N`；`CustomPortraitPath` 按等级换图（+1 用 `_1`，+2 及以上 `_2`） |
| 癫狂回响实现（2026-12-15） | 来源判定不看 `LastInvolvedModel`（Hook 会把本遗物 push 到栈顶），改看 `ModelStack` 中本遗物下面那个模型是否 `CardModel`；`BranchingPlayerChoiceContext` 看 `Source` |
| 遗物表现（2026-12-15 定稿） | **与游戏内一致、不做额外处理**：拾取时（`AfterObtained`）不调 `Flash()`（已从噬灭之触/旧日胞衣去掉）；不做 PaelsClaw 式附魔 VFX；异形构造体不加“手牌有≥3费就闪”的额外脉冲。只保留：触发瞬间 `Flash()`、癫狂回响的 `Active` 脉冲 |
| 遗物反馈（2026-12-15 调研） | 效果要挂在遗物自己的钩子上；真正生效时 `Flash()`（头顶透明图标+音效+遗物栏粒子，同小提琴 Fiddle / `AfterPreventingDraw`）；有“可触发但未触发”阶段的用 `Status = RelicStatus.Active`（遗物栏脉冲，同佩尔之眼/臂甲），触发后 `Normal`、战后复位；详见 architecture §4.10。现有 5 个已实现遗物均已在触发点调 `Flash()`，尚未进游戏确认 |
| 性能墙 | **不作为约束**（用户：原版就有几千张卡的玩法） |

---

## 3. 待定项

1. **遗物 flavor 文案**：9 件遗物已补空串占位键（`zhs/eng relics.json`），具体文本待用户提供后替换。
2. **G1 脉冲表现**：桥接读不到 `RelicModel.Status`、测试环境截图未能捕捉 Active 脉冲；待用户实机确认（G1 标 👤）。

---

## 4. 三个必须先验证的机制（骨架期）

| ID | 要验证什么 | 为什么 |
|---|---|---|
| R1 | `AfterDeath` 里延后 `AutoPlay` 的可用时机 | 决定「超引力核心」实现路径 |
| R3 | 1 层无实体是"整回合"还是"一次" | 决定「旧日胞衣」文案 |

---

## 5. 建议的下一步顺序

1. **进游戏验证**：B 组其余（噬灭之触 B2/B4–B6 等）+ 2026-12-15 晚的高亮/BBCode、异形构造体选牌回归；补遗物 `flavor` 文案（9 条，待用户给文本）；宣传图/封面预览按 2026-12-16 改动重出。进 act 3 测试时注意：先古按地图种子 3→4 池子 25% 出现，可用**退出到主菜单 → 放弃当前游戏 → 开始新游戏**reroll（不用重启游戏进程；别反复 `act GLORY`，会报 disposed NBossMapPoint）。
2. **B 组（噬灭之触）** 剩余项（B2/B4–B6 等）也还没测。
3. **阶段 4**：可选美术（Mod 封面）、联机与存档回归、打包 → 工坊上传工作区（需用户明确指令才能上传）。

---

## 6. 已知风险与限制

- **卸载 mod 后读旧档会缺 id**，不承诺兼容，需在 README 与工坊简介写明。
- 多人要求全端同版本。
- 「超引力核心」最可能出问题（死亡结算重入），优先验证。
- 「疑团碎屑」改共享地图，多人下"一人拿全队生效"是设计意图。

---

## 7. 工程侧待办（非代码）

- `STS2Mods.sln` 需要 Git 管理员加入 `DevouringVoid.csproj`（根级文件不归本项目会话改）。
- 根级 `README.md` 项目表需 Git 管理员补一行。
- 工坊上传工作区 `src\ModUpload\DevouringVoid\` 尚未创建；`workshop.json` 的 `title`/`description` 留 `null`。
- 署名统一 `Axian`，不要用 `Yu`。
- 本项目尚未提交 git；首次提交由本项目会话自助完成（路径限定 `-- src/AncientEventMod1_DevouringVoid`），提交信息带 `Session:` 行。

---

## 8. 已踩到的坑（已记入 lessons）

批量文本替换时用 PowerShell 的 `Get-Content`/`Set-Content` 处理 UTF-8 中文文档，被当成 GBK 读取，
写回后 9 个文件变成乱码，已全部重写修复。**后续批量改中文文件必须显式用 UTF-8 读写。**

阶段 0 新增：
- 模型 ID 规则：`<MOD>_<CATEGORY>_<TypeName>` 且**会拆驼峰**（`DevouringVoid` → `DEVOURING_VOID`），所以先古 ID 是 `DEVOURING_VOID_EVENT_DEVOURING_VOID`；遗物/卡牌显式用了 `ModelPublicEntryOptions.FromFullPublicEntry` 拿短 ID。
- 事件对话的 Next 按钮需要 `<lineKey>.next` 本地化键（每个对话序列除最后一行外）。
- `export_presets.cfg` / `project.godot` 带 UTF-8 BOM 时 Godot 认不出导出预设（报 `Invalid export preset name`）。
- 扩展原版本地化表的文件必须放 `res://<ModId>/localization/<lang>/<table>.json`，放根 `localization/` 会覆盖原版表。
