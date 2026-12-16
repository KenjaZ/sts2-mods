# 实现任务表

> 从简单到难、从基础到末端。**每个任务都是可独立验证的最小闭环。**
> 玩法规格见 [../gameplay/current-design.md](../gameplay/current-design.md)；API 细节见 [architecture.md](architecture.md)。

最后更新：2026-12-14

---

## 0. 难度评级口径

| 等级 | 含义 | 典型特征 |
|---|---|---|
| ⭐ | 纯注册/纯数据 | 只写类、写 JSON，不改引擎行为 |
| ⭐⭐ | 单钩子 | 一个原生 hook 里做一件事，无时序竞争 |
| ⭐⭐⭐ | 多钩子或带状态 | 需要自存状态、跨战斗/跨回合、要注意联机确定性 |
| ⭐⭐⭐⭐ | 引擎边缘 | 要 patch 引擎、处理重入/时序/表现层 |
| ⭐⭐⭐⭐⭐ | 未验证路径 | 依赖实测结论，失败要换方案 |

**依赖记号**：`←` 表示前置任务。

---

## 阶段 0 · 骨架（第一天，全部 ⭐）—— ✅ 2026-12-14 已完成并在游戏内验证

目标：**游戏能加载、能用开发控制台直接打开这个先古事件，并看到 9 个选项。**

| 编号 | 任务 | 难度 | 依赖 | 关键实现 | 验收标准 |
|---|---|---|---|---|---|
| **T01** | **事件入口** | ⭐ | — | `DevouringVoidCode/Entry.cs`：Mod 初始化 + `ModContentPackBuilder` 空壳；`Models/Ancients/DevouringVoid.cs` 继承 `ModAncientEventTemplate`，`IsValidForAct(act) => act.Index == 2`，`GenerateInitialOptions()` 先返回 1 个 `PROCEED` | 游戏 Mod 列表出现 `Devouring Void`；日志无异常；控制台 `ancient DEVOURING_VOID` 能进事件并正常退出 |
| **T02** | **本地化 JSON** | ⭐ | T01 | **`DevouringVoid/localization/zhs`、`DevouringVoid/localization/eng`**（pck 内 `res://DevouringVoid/localization/...`，由游戏按 ModId 合并进原版表；放项目根 `localization/` 会覆盖原版表）下建 4 张表：`ancients.json` / `relics.json` / `cards.json` / `enchantments.json` | 事件页显示中文标题与描述；切英文后显示英文；缺键不报错、不空白 |
| **T03** | **遗物列表注册** | ⭐ | T01 | 9 个 `RelicModel` 空壳（`Rarity => RelicRarity.Ancient`），`pack.Relic<T>()` 全部注册；先古 `AllPossibleOptions` 用 `CreateModRelicOption<T>()` 返回 9 个；**分组抽 3 已提前实现在 `GenerateInitialOptions`** | 事件里每次显示 3 个选项（三组各 1）；点任意一个能拿到遗物并结束 |
| **T04** | **卡牌注册** | ⭐ | T01 | `ParasiticUmbilical`（原 `UmbilicalParasite`，2026-12-15 改名；`CardType.Status`）、`DeathRay`（0 费攻击）两个空壳，`pack.Card<T>()` 注册 | RitsuLib 调试面板能搜到并加入手牌；卡面显示标题（占位图缺失不崩） |
| **T05** | **附魔注册** | ⭐ | T01 | `Devour` 继承 `ModEnchantmentTemplate`，`pack.Enchantment<T>()` 注册，`CanEnchant` 用默认 | 调试面板能给任意一张牌加「噬灭」附魔，卡面显示附魔名 |

> T01–T05 完成 = **骨架验收点**。此时内容全是空壳，但注册链路已通，后面每加一件都在这个闭环里验证。

---

## 阶段 1 · 简单机制（⭐ 到 ⭐⭐）—— ✅ 2026-12-14 已完成并在游戏内验证

| 编号 | 任务 | 难度 | 依赖 | 关键实现 | 验收标准 |
|---|---|---|---|---|---|
| **T06** | 旧日胞衣 | ⭐ | T03 | `HasUponPickupEffect=true`；`AfterObtained` 调 `CreatureCmd.LoseMaxHp(15)`；`BeforeCombatStart` 调 `PowerCmd.Apply<IntangiblePower>(1)` + `RegenPower(4)`（2026-12-16 调整） | 拾取后最大生命 -15；每场战斗头顶出现 1 层无实体 + 4 层再生；存档读档仍生效 |
| **T07** | 噬灭附魔本体 | ⭐⭐ | T05 | `OnEnchant()` → `Card.AddKeyword(Exhaust)`；`EnchantPlayCount(n) => n + 1`；卡面显示"消耗 + 重放 1" | 加附魔后牌打出两次再消耗；重放次数在卡面提示里正确 |
| **T08** | 噬灭之触 | ⭐⭐ | T07 | `AfterObtained` 遍历 `Owner.Deck.Cards`，只处理 `Type == Attack || Type == Skill` 且 `CanEnchant(card)` 为真才 `CardCmd.Enchant`（2026-12-16） | 拾取时牌库的攻击/技能牌都带上噬灭；能力/诅咒/状态/已附魔牌**没有**被附；之后新抓的牌不带 |
| **T09** | 异形构造体 | ⭐⭐ | T03 | `AfterCardPlayed` 里读 `cardPlay.Resources.EnergySpent >= 3`；随机手牌 `EnergyCost.SetThisCombat(0)`（2026-12-16 由本回合改） | 打出 ≥3 实际费用牌后，手牌随机一张变 0 费且持续到本场战斗结束；0 费牌不再触发 |
| **T10** | 极聚化能量 + 死光 | ⭐⭐ | T04 | **2026-12-15 调整**：`BeforeHandDraw`（同原版冷光 `RadiantPearl`）+ 首回合，加 2 张死光入手（排在初始手牌最左）；死光为**技能牌**（2026-12-16）、带**保留/消耗**、`MaxUpgradeLevel=1`、`CardsVar` 动态值（普通 2 张 / 升级 3 张）；`OnPlay`：`Damage(5, Unblockable)` → 生成 `Cards` 张升级稀有攻击（限本角色池）→ 加虚无/消耗 → `SetThisTurn(0)` → 入手 | 战斗开始手里有 2 张死光（最左）；打出后掉 5 血、手牌多 2 张免费升级稀有攻击（升级版 3 张）；死光打出后进消耗堆；回合结束生成牌被虚无消耗 |

---

## 阶段 2 · 带状态与多钩子（⭐⭐⭐）—— 🟡 2026-12-15 代码已完成（**尚未进游戏验证**）

> 遗物反馈约定（2026-12-15 调研，见 architecture §4.10）：效果真正生效的钩子里调 `Flash()`（人物头顶图标）；
> 存在"可触发但尚未触发"阶段的遗物用 `Status = RelicStatus.Active`（遗物栏脉冲），触发后 `Normal`，战后复位。

| 编号 | 任务 | 难度 | 依赖 | 关键实现 | 验收标准 |
|---|---|---|---|---|---|
| **T11** | 诡异脐带（遗物） | ⭐⭐⭐ | T12 | ✅ 代码（未测）：`BeforeCombatStart` → `Flash()` → `CardPileCmd.AddToCombatAndPreview<ParasiticUmbilical>(Owner.Creature, PileType.Draw, 1, Owner, CardPilePosition.Random)`（同原版 `TeaOfDiscourtesy`）；**牌组里没有这张牌**，每战新生成一张；`[SavedProperty] public int StrengthStacks`（`ShowCounter=true`、`DisplayAmount` 同 Girya，`AddStrengthStacks()` 给卡调用）；`BeforeCombatStart` 里 `StrengthStacks > 0` 时 `PowerCmd.Apply<StrengthPower>(..., StrengthStacks, ...)` 重挂力量 | 每次进战斗抽牌堆随机多 1 张寄生脐带（不在牌组）；累计力量在下一场战斗仍生效；遗物计数显示累计力量 |
| **T12** | 寄生脐带（卡） | ⭐⭐⭐ | T04 | ✅ 代码（未测）：`HasTurnEndInHandEffect=true`；`OnTurnEndInHand`：`CreatureCmd.Damage(ctx, Owner.Creature, DynamicVars.HpLoss.BaseValue, Unblockable\|Unpowered\|Move, this, null)`（**失去 3 点生命值**，`HpLossVar(3m)`）→ 找 `CrawlingUmbilical` 调 `AddStrengthStacks(1)` + `PowerCmd.Apply<StrengthPower>(..., 1m, ...)` → `FakeUpgrade()`。**2026-12-15 改版**：去掉 `Ethereal`（只留 `Unplayable`）；`MaxUpgradeLevel=0` + 假升级等级（参考 `Wither`：+3/级、**2026-12-16 上限 +2**、`Title` 加 `+N`，每战新发的从 0 级开始）。**2026-12-15 晚**：删除复制效果（不再 `CreateClone()` / 往抽牌堆加复制）；新增升级卡图 `CustomPortraitPath`：0 级原图、+1 用 `umbilical_parasite_1.png`、+2 用 `umbilical_parasite_2.png`（上限） | 手里结算后：**失去 3 点生命值**（+1 级 6、+2 级 9，封顶）、力量 +1，然后本牌升级显示「寄生脐带+1」并换 +1 卡图（+2 用 +2 图；+2 后再触发不再升级但仍扣 9 血/加力量）；**没抽到的无事发生**；无虚无（回合末进弃牌堆、本场可再抽到）；不再复制 |
| **T13** | 癫狂回响 | ⭐⭐⭐ | T03 | ✅ 代码（未测）：`AfterCardDrawn` 中 `_triggeredThisTurn`/`fromHandDraw`/`card.Owner` 过滤；**来源判定改用 `IsCardEffectDraw()`**：`Hook.AfterCardDrawn` 调遗物前会把遗物 push 到栈顶，所以不能用 `LastInvolvedModel`（那是遗物自己）；改为看 `ModelStack` 里 this 下面那个模型是否 `CardModel`，`BranchingPlayerChoiceContext` 则看 `Source is CardModel`。触发后 `Flash()` + `Status=Normal`，`CardPileCmd.Draw(choiceContext, 2, Owner)`，每张 `EnergyCost.SetThisTurn(RunState.Rng.CombatEnergyCosts.NextInt(4))` + `NCard.FindOnTable(...)?.PlayRandomizeCostAnim()`；`AfterSideTurnStart` 重置并 `Status=Active`（PaelsEye 式）；`AfterCombatEnd` 复位 | 打出抽牌卡时额外抽 2 张且费用随机 0–3；回合开始抽牌不触发；每回合只触发一次；遗物栏在可触发时脉冲、触发时头顶闪图标 |
| **T14** | 疑团碎屑 · 地图 | ⭐⭐⭐ | T03 | ✅ 代码（未测）：`HasUponPickupEffect=true`；`AfterObtained` 遍历 `Owner.RunState.Map.GetAllMapPoints()` 把 `RestSite` 改 `Unknown`，再 `RunManager.Instance.InvokeMapChanged(clearDrawings: true)` | 第三层地图所有休息处变问号；存档读档仍是问号；**所有玩家都看到变化** |
| **T15** | 疑团碎屑 · 战后补偿 | ⭐⭐⭐ | T14 | ✅ 代码（未测）：`BeforeCombatRewardOffered(rewards, room)` 且 `rewards.Player == Owner`；`Owner.RunState.Rng.Niche.NextBool()` 随机分支；升级候选 `Owner.Deck.Cards.Where(IsUpgradable)`，优先 `CurrentUpgradeLevel == 0`，用 `RunState.Rng.Niche` 抽一张 `CardCmd.Upgrade(target)`；升级分支无可升级牌时退回休息；休息 = `Flash()` + `PlayerCmd.MimicRestSiteHeal(Owner, playSfx: false)`（实际触发时 `Flash()`） | 每场战斗后**只有一个**补偿，且随战斗随机变化；休息时枕头加成与特效正常触发；升级会挑未升级的牌；触发时头顶闪图标 |

---

## 阶段 3 · 引擎边缘（⭐⭐⭐⭐ / ⭐⭐⭐⭐⭐）

| 编号 | 任务 | 难度 | 依赖 | 关键实现 | 验收标准 |
|---|---|---|---|---|---|
| **T16** | 超引力核心 | ⭐⭐⭐⭐⭐ | T03 | ✅ 代码（未测）：**2026-12-16 追加击破格挡**：`AfterDamageGiven` 看 `result.WasBlockBroken` + `cardSource`（你的 Attack）+ `target.IsEnemy`，与 `AfterDeath` 按 `(source,target)` 去重；`AfterDeath` 判定 `source.Owner == Owner && source.Type == Attack`、敌人、`wasRemovalPrevented == false`、有存活敌人；**不在钩子里打牌**：入队 `source.CreateDupe(Owner)`（击杀当下复制，此时 source 在 Play 堆）+ `Flash()`；`AfterCardPlayedLate` 里（`!IsLastInSeries` 则等重放结束、`_flushing` 防嵌套）while 循环 `CardCmd.AutoPlay(ctx, replay, null)`；每场最多 **20** 次；`BeforeCombatStart` / `AfterCombatEnd` 复位；无敌人不触发 | 攻击牌击杀敌人后对随机敌人（AnyEnemy 随机存活）再打出一次；连锁能发生；不卡死/不重入（**R1**）；无敌人不触发；入队时头顶闪图标 |
| **T17** | 盲目之种 · 数值 | ⭐⭐⭐⭐ | T03 | ✅ 代码（未测）：`Integration/BlindSeedPatches.cs` Harmony prefix 补 `CreatureCmd.Damage` 8 参核心重载：`dealer.Player` 持有 BlindSeed + `Move` 且非 `Unpowered` → `props |= Unblockable`；`TryModifyPowerAmountReceived` 把施加给自己的 `WeakPower` / `FrailPower` / `VulnerablePower` 归零（2026-12-16 扩展），`AfterModifyingPowerAmountReceived` 里 `Flash()`（只影响能量/不涉及星费） | 玩家攻击直接穿格挡掉血；玩家无法被施加虚弱、脆弱、易伤（并 Flash）；只影响自己的攻击，不影响敌人与其他伤害 |
| **T18** | 盲目之种 · 意图 | ⭐⭐⭐⭐ | T03 | ✅ 代码（未测）：`Integration/BlindSeedPatches.cs`：`NIntent.UpdateIntent` prefix 把 `intent`（`ref`）换成 `UnknownIntent`；`NIntent.OnHovered` prefix 本地玩家持有时跳过；另补 `Creature.HoverTips` getter prefix 去掉意图 hover tips（保留 Powers） | 敌人头顶显示问号图标；悬停意图/敌人本体**不显示**意图说明；敌人实际行动正常 |

---

## 阶段 4 · 收尾

| 编号 | 任务 | 难度 | 依赖 | 验收标准 |
|---|---|---|---|---|
| **T19** | 占位美术 + pck | ⭐⭐ | T10–T18 | 16 张占位图就位，`dotnet build` 导出 pck 后游戏内图标/卡面正常显示，无粉红缺失贴图 |
| **T20** | 联机回归 | ⭐⭐⭐ | T19 | 2 人局：先古抽取一致、地图一致、奖励各自结算、无状态分歧日志 |
| **T21** | 存档回归 | ⭐⭐ | T19 | 事件中途存档/读档；带全部遗物/卡/附魔的存档能正常读回 |
| **T22** | 打包 & 上传工作区 | ⭐ | T20 T21 | `src/ModUpload/DevouringVoid/content/` 三件套齐全，`verify.cmd` 全绿（**上传需用户明确指令**） |

---

## 关键验证点（决定方案是否要换）

这三条**必须在对应任务里先跑通**，跑不通就要改设计实现路径：

| 验证 | 在哪个任务 | 若失败怎么办 |
|---|---|---|
| **R1** `AfterDeath` 里延后 AutoPlay 的可用时机 | T16 | 改为记录击杀、在下一张牌结算后统一重放；最坏情况降级为"每回合一次" |
| **R3** 1 层无实体是"整回合"还是"一次" | T06 | 只改卡面文案，不改引擎 |

---

## 建议的执行节奏

1. **T01→T05 一次做完**：这五个是同一个闭环，拆开做没有收益。
2. **T06→T10 按表顺序**：每个都单钩子，出问题好定位。
3. **T12 先于 T11**：卡本体跑通了，遗物只是"每战塞一张"，反过来会白调。
4. **T16 单独安排**：它最可能改方案，别和其他任务混在一起。
5. **T17/T18 分开提交**：一个是数值管线、一个是表现层，混在一起不好回滚。

---

## 与文档的对应关系

| 阶段 | 需要同步更新的文档 |
|---|---|
| T01–T05 | `architecture.md` §2 注册表、`onboarding.md` §4 |
| T06–T10 | `architecture.md` §4.1–4.5 |
| T11–T15 | `architecture.md` §4.2 / §4.7 / §4.8 |
| T16–T18 | `architecture.md` §4.6 / §4.9、`lessons.md`（新发现的引擎事实） |
| T19–T22 | `ui-and-assets.md`、`handoff.md`、`README.md` |
