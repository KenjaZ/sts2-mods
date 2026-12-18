# 交接状态

最后更新：2026-12-19

---

## 2026-12-19 正式版 1.1.0

- **版本**：`DevouringVoid.json` 升为 **1.1.0**；`src\ModUpload\DevouringVoid\content` 已更新为 1.1.0 发布二进制；尚未上传 Steam。
- **发布产物**：Release DLL `65,024 B`（SHA256 `495B38C725C0042AC88BA53FC01803C833FBE121FFB1E0D9C9C98A44511B69BC`）、PCK `7,459,872 B`（SHA256 `144FF380F34BF28C96B154B0D527A2CF6144EDDEBABF460E0ADAF054A7313779`）、manifest **1.1.0**；`dist\DevouringVoid-v1.1.0.zip` 已生成（内含标准名 `DevouringVoid.dll/.pck/.json`）。
- **上传工作区校验**：`ModUpload\verify.cmd DevouringVoid` = 11 项通过、0 警告、0 阻断；`workshop-description` 与工作区副本一致；`workshop.json.changeNote` 已写 1.1.0。
- **修复**：
  - 癫狂教徒倾听删牌恢复原版 `CardPileCmd.RemoveFromDeck` 预览/动画，不再隐藏被删牌。
  - 幻象离开手牌（进弃牌堆/消耗堆）时移除本回合随机费用修正，手牌费用恢复（Q11）。
- **功能开关**：
  - `force_act3_ancient` 与 `force_second_unknown_event` 均作为正式功能放回 RitsuLib「功能开关 / Features」区，默认关闭，共用主机权威 Sidecar 同步。
  - 第二问号开关不以地图节点为作用面；每幕第二个 `?` 强制为事件并触发该幕模组事件；第一个 `?` 若为事件会先把目标事件移到事件池末尾保留。
- **测试用例**：已按功能重排为 1–8 组并精简，删除 H13、I8 及 r1 环境备注；用户已验证 B4/B5/B6/B9、H5/H12、I13、J8、K/L 组、Q8/Q9/Q10、R2/R3/R7。
- **尚未复测**：删牌动画、Q11 费用恢复、新开关 S 组、Act1/Act2 其余边界、联机/存档。

---

## 2026-12-18 未发布刷新（历史）

- **版本/发布**：版本号保持 **1.0.2**，未上传 Steam。`src\ModUpload\DevouringVoid\content` 仍是 1.0.2 发布二进制；本轮只更新了工坊描述、主图/预览图和项目文档。
- **内容**：Act1「癫狂教徒」、Act2「考古遗迹」、未知烙印→吞噬烙印+、幻象、事件遗物「诅咒雕像」已实现并实测主流程；事件遗物已改名为「诅咒雕像」，`CURSED_ARTIFACT.flavor` 为空串，遗物详情不再露出原始键；事件选项卡牌悬停提示改用 `EventCardHoverTips`（卡牌预览+关键词+文本兜底）。
- **美术/工坊**：事件背景左侧保留裁切；寄生脐带 0/+1/+2 新图；封面标题改为「虚空噬灭 / VOID DEVOURER」；A 海报换新卡面，新增海报 2（事件篇，无任何一期/二期字样）。工坊 `image.png`、`previews/01..07`、`workshop-description.bbcode.txt`、`workshop.json.changeNote` 已更新；`03-map.jpg` 保留。无格式介绍在 `docs\release\mod-description-plain.txt`。
- **工坊预览顺序**：`01-poster-1-starfall.jpg`、`02-poster-2-cult-and-ruins.jpg`、`03-map.jpg`、`04-ancient-room.jpg`、`05-cards.jpg`、`06-act1-background.jpg`、`07-act2-background.jpg`；全部小于 1 MB。更新后的工坊描述约 5,936 字符，来源与 `docs\release\workshop-description.bbcode.txt` 一致。
- **新增正式功能开关（当时尚未进游戏验证）**：`force_second_unknown_event`。不改地图；每幕进入第二个 `?` 时强制解析成事件，并返回本幕对应事件（Act1 MadCultist / Act2 ArchaeologicalRuins）；第一个 `?` 若为事件会先把目标事件移到事件池末尾保留。Act2 仍检查所有玩家的 `IsAllowed`。设置持久化到 `settings_second_unknown.txt`，与 Act3 强制开关共用主机权威 Sidecar 广播。
- **未测试/未验证**：见下方 TestPlan 及本节末尾；重点仍为 Act1 多次倾听/无可移除牌、Act2 出现条件与 0/X 费、诅咒雕像/幻象/未知烙印的存档与多人、Cursed Statue 过滤/无候选/多回合、真实鼠标悬停、英文 locale、B 组其余、R 组、T32 回归。海报/封面仅预览，未导入游戏或上传工坊。

## 1. 当前状态

**阶段 0 + 阶段 1（T01–T10）已在游戏内验证；2026-12-15 又改了 3 处 + **阶段 2（T11–T15）全部代码写完**（寄生脐带、诡异脐带完整版、癫狂回响、疑团碎屑地图+补偿；表现上按原版只保留触发 Flash / 癫狂回响的 Active 脉冲，去掉了拾取时的额外 Flash）。同日**寄生脐带再改版**：去虚无、失去 3 点生命值（不再是生命上限）、触发后自身假升级（参考 `Wither`，+3/级、无上限、每战新发从 0 级）。**2026-12-15 第一轮用例测试（r1）已完成**：事件流程/美术、C（C1–C5）、D（D1–D4/D7）、E（E1–E13）通过。**2026-12-15 晚：阶段 3 代码写完（T16 超引力核心、T17 盲目之种·数值、T18 盲目之种·意图）**；同时按用户要求补了事件选项/遗物描述的 BBCode 高亮（`[purple]噬灭[/purple]`、`[gold]`、`[blue]`），并让异形构造体选牌复用 `MummifiedHand` 的优先级（优先当前真需要能量、非 X 费的牌；只影响能量）。**2026-12-15 晚第二轮（r2）完成了 F 组测试**：F 组剩余全部项通过（诡异脐带/寄生脐带：每战加牌、预览/Flash、无复制、失去生命值、假升级 +1→+2→+3、+1/+2 升级图、力量计数跨战/读档、tooltip 等）；证据 `out\DevouringVoid\2026-12-15-f`。**r2 续：G 组测试**：G2–G7、G10–G13 通过（首次卡牌抽牌 +2、费用随机 0–3、正常抽牌/非卡牌抽不触发、每回合一次、手牌上限、Offering 抽 3 只触发一次、战后复位）；G1（Active 脉冲）与 G8（Normal 视觉）桥接读不到 Status、截图差分 0（G1 待用户实机看；G8 由 G6/G7 行为佐证）；G9 可选未测；G14 多人 ⏸；证据 `out\DevouringVoid\2026-12-15-g`。**r2 续：H 组测试**：H1–H4、H6–H11、H14 通过（疑团碎屑改地图/旅行/存读档/休息与升级二选一/升级边界/皇家枕头已测；H9 头顶 Flash 未截图）；H5 多人 ⏸；H12/H13/H15 🧠；证据 `out\DevouringVoid\2026-12-15-h`；act 3 先古按地图种子 25% 出现，本测试靠**重开新局 reroll** 4 次命中噬灭虚空。**遗物 outline 改黑边**：9 张 `images/relics/*_outline.png` 已由纯白剪影改纯黑（alpha 不变；白版备份 `docs/art/backups/20261215_outline_white/`），重导 pck（21:06:42），遗物栏实测无白衬底。**遗物 flavor**：9 件遗物在 `zhs/relics.json`、`eng/relics.json` 补了 `*.flavor: ""` 占位并重新导出部署（PCK 20:55:54），文案待用户提供。**r2 续：I/J 组测试**：I1–I7、I9–I10 通过（I8 上限 20 未达，🧠；I10 顺序由代码保证）；J1–J7、J9–J10 通过；J8 多人 ⏸；证据 `out\DevouringVoid\2026-12-15-ij`。**新房间背景**（暖粉橙光 新1，2048×1152）已重新导入并导出 pck（22:01:53），在噬灭虚空事件中确认显示。**仍未测：B 组、高亮/选牌回归**。下一步 = 这些 + G1 实机；ACDE 剩余交用户实机。**2026-12-16 平衡改动与补测**：死光改为技能牌；噬灭之触只附魔攻击/技能；盲目之种追加免疫脆弱/易伤；寄生脐带升级上限 +2；疑团碎屑 + 小邮箱联动。已测（`out\DevouringVoid\2026-12-16-balance`）：上述改动全部通过（B1/B3/B10、E3/E15、F21/F22/F24/F25、H16、J6/J9）；H16 发现：小邮箱的 2 瓶药水出现在**单独的「搜刮！」奖励界面**（先于正常战斗战利品，不并入同一列表）。**2026-12-16 第二批（已实机，`out\DevouringVoid\2026-12-16-batch2`）**：旧日胞衣 15 最大生命 + 开战 4 再生；异形构造体 0 费持续本场战斗；超引力核心击杀或击破格挡触发（按用户口径**满足条件即触发、不去重**：同击破盾+击杀触发 2 次；重放再破盾/击杀继续连锁；全体攻击同理）；新增 RitsuLib 设置页开关「强制第三层出现噬灭虚空」（默认关；只对新开局生效）；全部通过（C1/C2、D1/D3、I11/I12/I14、O1–O4）。构建 DLL 45,056 / PCK 4,055,016（18:53）；测试后开关已恢复关闭、游戏已停止。**2026-12-16 晚：开关改为主机权威（参考 RelicTrade）**：主机在 `BeginRunForAllPlayers` 前用 RitsuLib Sidecar 广播开关；客户端只采用主机值。2 人测试（`out\DevouringVoid\2026-12-16-host-sync`，host 1001/client 1002）：host on + client local off → 两端都强制（client `local=False force=True` 且 ancient=DEVOURING_VOID）；host off + client local on → 两端都不强制（client `local=True force=False`）；单机 on 仍强制。构建 DLL 49,664 / PCK 4,055,080（19:21）；测试后开关恢复 false、游戏停止。**2026-12-16 v1.0.0 发布构建**：测试开关 / 主机同步 / force-act3 日志全部包在 `#if TEST_BUILD`，默认 `TestBuild=false`；Release DLL 38,400 B（19:41:14）、PCK 4,055,080 B（19:53:06）；`strings` 检查无 `ForceAncient`/`force-act3`/`DevouringVoidSettings`，启动冒烟日志只有 `DevouringVoid initialized`，RitsuLib 设置页无本模组测试页。已建 `ModUpload\DevouringVoid\`（内容三件套 + 未改的封面 `image.png` + workshop.json 1.0.0），`verify.cmd DevouringVoid` 10 项通过 / 0 警告 / 0 阻断；尚未上传。海报三版见 `docs\art\promo\`，封面未改。**

| 项 | 状态 |
|---|---|
| 目录与工程文件 | ✅ `<WORKSPACE>\src\AncientEventMod1_DevouringVoid` |
| 构建验证 | ✅ `dotnet build` 0 error；DLL + PCK 产出并部署到游戏 `Mods\DevouringVoid` |
| 玩法规格 | ✅ `docs/gameplay/current-design.md`（第一阶段已定稿）；✅ `docs/gameplay/phase-2-design.md`（第二阶段 2026-12-18 定稿并全部实现） |
| 技术映射 | ✅ `docs/development/architecture.md`（含 8 条风险；第二阶段映射见 §4.12） |
| 术语表 | ✅ `docs/localization/glossary.md` |
| 美术清单 | ✅ `docs/development/ui-and-assets.md`（17 必需 + 1 可选，含房间背景） |
| 策划图 | ✅ `docs/art/design_sheet_devouring_void.png`（+ 生成脚本） |
| 开发任务表 | ✅ `docs/development/implementation-plan.md`（T01–T23 已有；第二阶段 T24–T31 已实现/已产出，T32 待补测） |
| 测试用例 | ✅ `docs/development/test-plan.md`（1–8 组，2026-12-19 精简重排；用户已验证 B4/B5/B6/B9、H5/H12、I13、J8、K/L、Q8/Q9/Q10、R2/R3/R7；S 组为新开关待测） |
| 美术生成说明书 | ✅ `docs/art/asset-generation-brief.md`（**只写硬规格，不写内容指导**；含房间背景） |
| 美术资源 | 第一阶段 17/18：`images/bg_devouring_void.png` = 用户提供的 **2048×1152**（16:9；2026-12-15 换为用户第 3 批候选中的「新 1」暖粉橙光版，上一版备份在 `docs/art/backups/20261215_bg_replace/`，更早 1024 版在 `docs/art/backups/20261214_bg_1024/`）；地图节点图标本体 + 描边已定稿（278×278）；历史记录图标本体 + 描边已定稿（88×88，MiniMax 生成，白底转 alpha + 生成对位白描边）；两张卡面已定稿（`death_ray.png` 512×720 先古卡、`umbilical_parasite.png` 512×389 普通状态卡，均为用户提供 GPT 图裁切）；**寄生脐带 0 级与 +1/+2 升级图（3 张）**于 2026-12-18 换为用户提供的画风优化版（源图 1024×1024，纵向取 y=80–858 的 1024×778 区域缩放到 512×389；+2 为上限；旧图与新源图备份在 `docs/art/backups/20261218_umbilical_style_optimized/`）；附魔图标已定稿（`images/enchantments/devour.png`，256×256）；9 张遗物图标全部定稿（均为用户提供 GPT 图：去白底转 alpha + 缩放到 256×256，**无内置描边**；2026-12-15 晚按用户要求去除原先的 `#5A5C62` 深灰描边，并各配由新主图生成的 `_outline.png` **纯黑轮廓**；旧主图/轮廓备份在 `docs/art/backups/20261215_relics_before_outline_removal/`，轮廓白版备份在 `docs/art/backups/20261215_outline_white/`）；仅剩可选 Mod 封面 `images/mod_image.png` 未产出；**第二阶段 7/7**：`images/cards/unknown_brand.png` 已定稿（512×389，2026-12-18 晚换为用户提供 GPT 图「未知烙印6_2」，纵向取 y=182–960 区域裁切（保留绳结与完整烙印）；提示词未提供；旧版与新源图备份在 `docs/art/backups/20261218_unknown_brand_v2/`），另 `images/cards/devouring_brand.png` 已定稿（512×389，2026-12-18 晚换为用户提供的 GPT 图「吞噬烙印1扩展」，未镜像，取 y=100–878 区域裁切（顶部裁到手指尖，保留完整手指）；提示词未提供；旧版与新源图备份在 `docs/art/backups/20261218_devouring_brand_extended/`）；`images/bg_mad_cultist.png` 已按 16:9 左侧保留裁切为 2048×1152（源图 2688×1344 备份在 `docs/art/backups/20261218_bg_mad_cultist/`；提示词未提供），实机确认默认事件布局全屏；`images/powers/devouring_brand_power.png` 为用户提供的 1024×1024 白底红旋涡，已去背并缩放到 256×256（源图备份在 `docs/art/backups/20261218_power_icon/`）；`images/bg_archaeological_ruins.png` 已按 16:9 裁切为 2048×1152（用户提供 GPT 图「考古遗迹5」，源图 2688×1344 / 2:1，左侧保留、从右侧裁到 2389×1344 后缩放；源图备份在 `docs/art/backups/20261218_bg_archaeological_ruins/`；提示词未提供）；`images/cards/illusion.png` 已定稿（512×389，用户提供 GPT 图「幻象4」，源图 1024×768 居中裁宽到 1011×768 后缩放；候选与源图备份在 `docs/art/backups/20261218_illusion/`；提示词未提供）；`images/relics/cursed_artifact.png` + `cursed_artifact_outline.png` 已定稿（256×256，用户提供 GPT 图「诅咒雕像3」，去白底转透明并缩放到 256×256，轮廓由主图 alpha 外扩 6px 生成纯黑；候选与源图备份在 `docs/art/backups/20261218_relic_cursed_artifact/`；提示词未提供）；第二阶段 7 个文件已全部产出；提示词记录见 `docs/art/prompts.md`（各轮候选/旧版备份在 `docs/art/backups/`）。⚠ 房间背景与 9 张遗物主图/轮廓已重新导入并导出 pck（2026-12-15）；unknown_brand.png / devouring_brand.png / bg_mad_cultist.png / 能力图标已随 Act1 构建导入并导出 pck（2026-12-18）；bg_archaeological_ruins.png / illusion.png / cursed_artifact.png / cursed_artifact_outline.png / 3 张寄生脐带卡面（2026-12-18 新图）待下次构建导入并导出 pck |
| `DevouringVoidCode/` | ✅ 阶段 0+1 + **阶段 2–3（F/G/H/I/J 已测）**：先古事件（3 组各抽 1）、旧日胞衣 / 噬灭之触（**2026-12-16 只附魔攻击/技能**）/ 异形构造体（2026-12-15 晚选牌优先级对齐 `MummifiedHand`）/ 极聚化能量 / 死光（**2026-12-16 改为技能牌**）/ 噬灭附魔 / 诡异脐带（每战加寄生脐带 + `[SavedProperty] StrengthStacks` + 开战重挂力量）/ 寄生脐带（**改版：无虚无；回合末失去 3 点生命值、+1 力量、然后假升级 `Wither` 式（+3/级、2026-12-16 上限 +2、标题 +N、每战新发 0 级）；2026-12-15 晚删除复制效果、升级卡图 0/+1/+2 换图**）/ 癫狂回响 / 疑团碎屑。死光 `BeforeHandDraw`（最左）+ 保留/消耗 + 升级版（2/3 张）；卡牌改用 **`ParasiticUmbilical` / `PARASITIC_UMBILICAL` / 寄生脐带 / Parasitic Umbilical**。**阶段 3 代码（2026-12-15 晚）**：超引力核心（击杀入队 dupe → `AfterCardPlayedLate` 循环 `AutoPlay`，本场上限 20，入队 Flash）；盲目之种（`Integration/BlindSeedPatches.cs`：玩家攻击加 `Unblockable`、意图换 `UnknownIntent` 并屏蔽 hover（含 `Creature.HoverTips`）、`TryModifyPowerAmountReceived` 归零 Weak/Frail/Vulnerable + Flash（**2026-12-16 扩展脆弱/易伤**））。**全部玩法已写完；2026-12-16 两批平衡改动均已补测（第二批：旧日胞衣 15/再生4、异形构造体本场、超引力核心击杀或破格挡，已实测；另有 Act3 强制先古测试开关）；B 组其余等仍待测** |
| 本地化 JSON | ✅ 中英各 6 张表（含 events/powers），位于 `DevouringVoid/localization/{zhs,eng}/`（pck 内 `res://DevouringVoid/localization/...`） |
| 占位美术 | ✅ 所有必需美术已用正式图（背景、地图节点、历史头像、9 件先古遗物图标、事件遗物诅咒雕像、5 张卡牌、附魔图标）；工坊主图 `src\ModUpload\DevouringVoid\image.png` 与 `docs/art/promo/` 的封面/海报已更新；游戏内 `images/mod_image.png` 未导入 |
| 进游戏验证 | ✅ 阶段 0（`out\DevouringVoid\2026-12-14-stage0`）；✅ 阶段 1（`out\DevouringVoid\2026-12-14-stage1`）；✅ 美术接入（`out\DevouringVoid\2026-12-14-art`）；✅ **r1**（`out\DevouringVoid\2026-12-15-r1`）：事件流程/美术、C/D/E 未测项。**2026-12-15 晚补充**：C6/C7/D6 按用户要求删除；A/C/D/E 剩余（A6–A9/A12、D5、E14）交用户实机；D7/E5 X 费已定（X 费不受免费影响是正常的）。测试档已从 Steam **modded** 当前进度重新复制（schema 27、65 epochs、62 revealed；无待揭示）；singleplayer/multiclient 已改为优先源 `steam\<id>\modded\profile1\saves`。 |
| 进游戏验证（r2） | ✅ **F 组**（`out\DevouringVoid\2026-12-15-f`）：F1/F2/F4/F5/F6/F12/F13/F14/F18/F19/F20/F21/F22/F24/F25/F26 通过（F3/F7/F8/F9/F15/F17/F23 已删不测）。✅ **G 组**（`out\DevouringVoid\2026-12-15-g`）：G2–G7/G10–G13 通过；G1 脉冲 👤 待实机；G8 🧠；G9 可选未测；G14 ⏸。✅ **H 组**（`out\DevouringVoid\2026-12-15-h`）：H1–H4、H6–H11、H14 通过；H5 ⏸；H12/H13/H15 🧠。✅ **I/J 组**（`out\DevouringVoid\2026-12-15-ij`）：I1–I7/I9–I10 通过（I8 上限 🧠）；J1–J7/J9–J10 通过；J8 ⏸。**发现**：遗物 inspect 缺 `flavor`（已补空串占位，文案待用户）；遗物 `_outline.png` 纯白导致白衬底 → 已全改纯黑（实测无白边）；新房间背景已重导并确认显示。**2026-12-16 补测**（`out\DevouringVoid\2026-12-16-balance`）：死光技能牌、噬灭之触只附魔攻击/技能、盲目之种免疫虚弱/脆弱/易伤、脐带上限 +2 通过；疑团碎屑+小邮箱联动见 H16（药水为单独「搜刮！」界面，先于正常战利品）。**2026-12-16 第二批（旧日/异形/超引力）实测通过（C1/C2、D1/D3、I11/I12/I14）；RitsuLib 开关 O1–O4 通过（`out\DevouringVoid\2026-12-16-batch2`）。2026-12-16 晚开关主机权威 O5/O6 过（`2026-12-16-host-sync`）。** |
| 未验证 | ⬜ **B 组其余**（噬灭之触：B2/B4–B6 等）、I13 破盾来源过滤（仅代码；敌人/非攻击/毒等打空格挡未单测）、2026-12-15 晚的高亮/BBCode 与异形构造体选牌回归、**遗物 flavor 文案**（占位空串已上，文本待用户）、G1 脉冲（用户实机）、G9（可选）、I8 上限分支（🧠 代码）；**ACDE 剩余交用户实机**（A6–A9/A12、D5、E14；地图节点需进 act 3）；英文 locale、4/9 遗物图标未露面（素材在 pck）、可选封面。 |
| 背景呈现 | ✅ 定稿为"可见区域精确铺满 + 深色垫底"：TextureRect 取设计坐标 `-118.65,-111.69 → 2038.65,1101.8`，16:9 下显示整张 16:9 图（不裁），非 16:9 比例露出的边缘用 ColorRect 补；见 `event_room_fullimage.png`。已放弃照抄原版过扫描（会裁掉四周约 16%） |
| 美术接入验证 | ✅ `src\TestPilot\out\DevouringVoid\2026-12-14-art\README.md`：两张卡面经 `CardAssetProfile.PortraitPath` 接入（此前为 RitsuLib 占位）后显示正常；历史头像出现在先古事件对话框、附魔图标出现在卡牌左上角；2K 背景铺满；**地图节点图标本轮没在游戏里看到**（当前局 act 3 分到原版先古，`act 3` 重跳 6 次均为同一先古） |

---

## 2. 本轮已定的决策（2026-12-14）

| 决策 | 结论 |
|---|---|
| 出现位置 | 只在 act 3，不加权，与原版三家等概率（加入本模组后为 4 家各 25%） |
| 强制 Act3 开关（2026-12-16；晚间改为主机权威；**1.0.1+ 发布构建包含**） | RitsuLib 模组设置 → 噬灭虚空 → 「强制第三层出现噬灭虚空」；默认关；仅新开局生效；`user://DevouringVoid/settings.txt`；`ActModel.GenerateRooms` postfix + 主机开局前 Sidecar 广播；客户端只采用主机值（本地开关只影响单人）；未做 late-join 重发 |
| 结构 | 9 件遗物分 3 组，每组各抽 1，共 3 选项 |
| 先古名字 | 中文「噬灭虚空」，英文 **Devouring Void**，id `DEVOURING_VOID` |
| 项目命名 | 目录 `AncientEventMod1_DevouringVoid`，ModId `DevouringVoid`，显示名「先古事件mod1 虚空噬灭 / Void Devourer」 |
| 噬灭之触 | 英文 **Devouring Tentacle**（"触"= 触须，**禁止** `Touch`） |
| 附魔作用面 | 拾取时**攻击牌/技能牌**一次性（2026-12-16），跳过能力/状态/诅咒/任务/已附魔 |
| 寄生脐带（2026-12-15 改名；同日再改版；2026-12-15 晚再删复制 + 加升级图；2026-12-16 上限 +2） | **无虚无**；每次触发**失去 3 点生命值**（不是上限；每 +1 级多 3 点、**最高 +2/9 点**；到 +2 后再触发仍失去 9 点、+1 力量，但不再升级）；+1 力量；**不再复制**（2026-12-15 晚删）；**触发后自身升级**（参考 `Wither`：`MaxUpgradeLevel=0` + 假升级、标题 `+N`；卡图 0 级原图 / +1 / +2）；**每场战斗由诡异脐带新生成的从 0 级开始**；**不进牌组** |
| 旧日胞衣 | 拾取扣 **15** 最大生命；每场战斗 1 层无实体 + **4 层再生**（2026-12-16） |
| 异形构造体 | 按实际打出费用判定，变 0 费持续**本场战斗**（2026-12-16 由本回合改） |
| 极聚化能量 | 战斗开始时（抽初始手牌前，同冷光 `RadiantPearl`）2 张死光入手，排最左；死光的稀有攻击**限本角色卡池**；死光为**技能牌**（2026-12-16）、带保留/消耗、0 费；普通 2 张、升级 3 张（2026-12-15） |
| 超引力核心 | 攻击牌**击杀或击破敌人格挡**时触发（2026-12-16 扩展）；**满足条件即触发、不去重**（同击破盾+击杀触发 2 次；重放可继续连锁）；允许连锁（加本场 20 次上限保护） |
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

1. **进游戏验证**：B 组其余（噬灭之触 B2/B4–B6 等）+ 2026-12-15 晚的高亮/BBCode、异形构造体选牌回归；补遗物 `flavor` 文案（9 条，待用户给文本）。进 act 3 测试时注意：先古按地图种子 3→4 池子 25% 出现，可用**退出到主菜单 → 放弃当前游戏 → 开始新游戏**reroll（不用重启游戏进程；别反复 `act GLORY`，会报 disposed NBossMapPoint）。
2. **B 组（噬灭之触）** 剩余项（B2/B4–B6 等）也还没测。
3. **阶段 4**：可选美术（Mod 封面）、联机与存档回归、打包 → 工坊上传工作区（需用户明确指令才能上传）。
4. **功能开关**：RitsuLib → 模组设置 → 噬灭虚空 → 功能开关 / Features → 「强制第三层出现噬灭虚空」；默认关闭，仅开新局生效；已实测 O1–O4，测试后已恢复关闭。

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
- 工坊上传工作区 `src\ModUpload\DevouringVoid\` 已创建并上传 1.0.0；1.0.1 待重新上传。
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

## 工坊发布（2026-12-16）

- 工坊条目：`3857149163`（https://steamcommunity.com/sharedfiles/filedetails/?id=3857149163）
- 标题：虚空噬灭 Void Devourer；可见性：public；标签：无（按作者要求留空）
- 版本：1.0.0（20:06 首发）→ 1.0.1（20:36）→ 1.0.2（22:11）→ **1.1.0**（2026-12-19 01:53 更新：Act1/Act2 事件、未知烙印/吞噬烙印、幻象、事件遗物，两个正式功能开关，修复倾听删牌动画与幻象离手费用）
- 语言：schinese + english 两个版本，标题与描述同填一份双语文案（1.1.0 描述 5,748 字符，含中文与 English 两段）
- 描述来源：`docs/release/workshop-description.bbcode.txt`（5,748 字符/7,977 字节，与工作区同名文件一致）。
  原稿 8,676 字节超过 Steam 8,000 字节上限，曾导致 `langfix` 报 `k_EResultInvalidParam`；
  完整原稿保留为 `docs/release/workshop-description.full.bbcode.txt`（工作区同名备份）
- 当前发布产物（1.1.0）：`DevouringVoid.dll` 65,024 B
  （SHA256 `495B38C725C0042AC88BA53FC01803C833FBE121FFB1E0D9C9C98A44511B69BC`）、
  `DevouringVoid.pck` 7,459,872 B（SHA256 `144FF380F34BF28C96B154B0D527A2CF6144EDDEBABF460E0ADAF054A7313779`）、
  manifest 585 B；合计 7,525,481 B，与工坊 `file_size` 一致
- 封面与预览：`image.png` 962,584 B；`previews/` 7 张 jpg（01/02 海报、03-map、04-ancient-room、05-cards、06/07 背景），均 < 1 MB
- 发布工作区：`src\ModUpload\DevouringVoid\`（`mod_id.txt`、`uploaded_content.txt` 已保存）
- 预览图：`03-map.png` 原 2,013 KB 超 1 MB，已压成 `03-map.jpg`（1920×1080，约 228 KB）；
  原图备份在 `docs/art/promo/preview_03-map_2560x1440.png`
- 多语言由 `src\ModUpload\langfix` 补写（官方上传器默认只写 english 槽位）；
  更新内容后要重新跑一次 langfix，否则 english 标题/描述会被上传器文本覆盖
- 待办：等待审核结果；`ModUploader status` 当前仍报 review 服务不可达

### 1.0.1 补回强制开关（2026-12-16 晚）

- 用户要求：`Act3 强制先古开关` 是多人同步功能，必须包含在发布构建；撤销三处 `#if TEST_BUILD` 并恢复 Entry 注册。
- 开关与主机权威 Sidecar 同步现在包含在 1.0.1 发布 DLL；移除 `force-act3` Info 日志与摄影用 console 命令。
- Release DLL **45,056 B**、PCK **4,055,080 B**、manifest **1.0.1**；`ModUpload\DevouringVoid\content` 已更新。
- 启动冒烟：RitsuLib 设置页左侧可见「噬灭虚空 / Devouring Void」页；游戏已停止。
- 工坊描述补充开关说明，文件 `workshop-description.bbcode.txt` 约 5,508 字符；更新上传后需再跑 langfix。
- 手动安装包：`dist\DevouringVoid-v1.0.1.zip`（含 `DevouringVoid\` 与 1.0.1 安装说明）。

### 1.0.2 修复重复到访先古时主机看不到选项（2026-12-16 晚）

- 日志证据（2026-12-16 21:16，Steam 多人局，host 76561198065947726 / client 76561199665015464）：
  `NEventRoom.SetupLayout()` 持续抛 `NullReferenceException`；事件同步日志显示主机和客户端都已生成 `EVENT.DEVOURING_VOID_EVENT_DEVOURING_VOID` 的选项。
- 根因：主机存档 `progress.save` 中该先古已有 `wins: 1`（`totalVisits = wins + losses = 1`），重复到访不会使用 `firstVisitEver`；而 `talk.ANY.0-0/0-1` 没有 `r` 后缀，`IsRepeating=false`。`GetValidDialogues` 返回空集合，`Rng.Chaotic.NextItem` 得到 null，随后在 `ancientDialogue.Lines` 处空引用，主机事件房间初始化中断，所以主机看不到选项。客户端首次到访走 `firstVisitEver`，因此正常。
- 修复：将 `talk.ANY.0-0r/0-1r` 标记为 repeating，并补 `0-0r.next`；同时把 `ancients.json` 中陈旧的选项描述同步到当前遗物数值（15 最大生命 + 4 再生、异形构造体直到本场战斗结束、超引力核心击杀或击破格挡、盲目之种免疫虚弱/脆弱/易伤、噬灭之触只附魔攻击/技能）。
- 产物：DLL **45,056 B**、PCK **4,055,432 B**、manifest **1.0.2**；新包 `dist\DevouringVoid-v1.0.2.zip`。两人必须都更新到 1.0.2 后重启/重载该局。

---

## 第二阶段设计（2026-12-18）

- **状态**：**第二阶段全部内容已实现**：Act1「癫狂教徒」、Act2「考古遗迹」、未知烙印、吞噬烙印、诅咒雕像、幻象；**已实测主流程**，存读档/多人/部分边界待补测。不新建 Mod，不改现有先古/9 遗物。
- **设计文档**：`docs/gameplay/phase-2-design.md`（唯一玩法口径）；`architecture.md §4.12` 是 API 映射；`implementation-plan.md` 阶段 5（T24–T32）；`test-plan.md` P/Q/R 组。
- **内容**：
  - Act1「癫狂教徒」：可反复倾听，每次 -6 HP + 随机删 1 张可移除牌（含基础牌，显示原版删牌预览/动画），可离开；无移除牌禁用倾听；夺取印记 = -9 最大生命 + 未知烙印。
  - Act2「考古遗迹」：阅读手稿选 2 张 Attack/Skill/Power（0/X 允许），永久 -1 费（可降费者）+ 永久虚无；牌组不足 2 张（每名玩家至少 2 张可选类型牌）不进入事件池；伸入裂缝 = 诅咒雕像 + 幻象。
  - 幻象：诅咒、永恒、不可打出；**仅在抽到时**随机当时已有手牌；之后抽到的牌不受影响；0-3、本回合；X/不可打出跳过；幻象离开手牌时移除本次费用修正并恢复手牌费用。
  - 未知烙印 → Act2 开始变为升级版吞噬烙印+；吞噬烙印是事件能力牌，基础 1 费/升级 0 费，仅攻击牌每段伤害按 `BlockedDamage` 获得等量格挡、`UnblockedDamage > 0` 获得 1 层再生；遗物/能力不触发。
  - 诅咒雕像：本场战斗进消耗堆的牌获得虚无；点击结束回合后（`AfterAutoPostPlayPhaseEntered`，惊逃同款）随机 AutoPlay 消耗堆中带虚无的 Attack/Skill（跳过 Unplayable 和可打出的诅咒/状态）；按原版 AutoPlay 结果进弃牌/消耗，不额外处理。
- **关键参考**：惊逃 = `Stampede`；真理石板 = `Tablet of Truth`；滑脚木桥 = `Slippery Bridge`；寻龙尺/富足 = `Dowsing`/`Abundance`。
- **Act1 实现（2026-12-18，已按 20:34/22:04 口径实测）**：`MadCultist` 走 `InitialPortraitPath=images/bg_mad_cultist.png`（2048×1152）与默认事件布局，实机 16:9 全屏；初始「倾听布道 / 夺取印记」二选一；听后「继续倾听 / 离开」；离开后显示“你猛然惊醒，意识到不能再听下去了。”，无选项只有「继续」；夺印后显示叙事场景，无额外选项只有「继续」。夺印选项悬停提示走 `EventCardHoverTips.For<UnknownBrand>()`（卡牌预览+关键词+文本兜底）；场景文字已加 BBCode 特效。`UnknownBrand` 在 Act2 `AfterActEntered` 转 `DevouringBrand+`；`DevouringBrandPower` 按每段 `BlockedDamage` 给格挡、`UnblockedDamage` 给 1 层再生；能力图标换成用户提供的 256×256 去背图标。证据 `out\DevouringVoid\2026-12-18-phase2-act2`。
- **Act2 实现（2026-12-18，已实测主流程）**：`ArchaeologicalRuins` 用 `InitialPortraitPath=images/bg_archaeological_ruins.png`；初始「阅读手稿 / 伸入裂缝」二选一；阅读选 2 张 Attack/Skill/Power 牌，永久 -1 费 + 虚无；伸入获得 `CursedArtifact` + `Illusion`；两分支完成后均只有「继续」。实机：痛击 2→1、打击 1→0 并获得虚无；牌组 10→11 出现幻象和遗物；抽到幻象时手牌费用随机；结束回合后遗物自动打出带虚无的死光。证据 `out\DevouringVoid\2026-12-18-phase2-act2`。
- **下一步**：补测存读档、多人、0/X 费与 X 费、无候选/过滤/多段/荆棘、事件出现条件等边界；T32 回归。事件选项悬停提示已于 22:50 修复（`EventCardHoverTips`），实机 hover 证据在 `out\DevouringVoid\2026-12-18-cards`。
