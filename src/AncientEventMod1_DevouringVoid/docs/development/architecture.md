# 架构与实现映射

> 本文说明**怎么实现**：每个玩法机制对应哪个原生 API、走哪条数据流、有哪些风险。
> 玩法规格见 [../gameplay/current-design.md](../gameplay/current-design.md)。
> 引擎事实来源：`tools\decompiled\sts2_full`（游戏 0.115.0）与 `tools\decompiled\ritsulib2`（RitsuLib 0.6.18）。

最后更新：2026-12-14

---

## 1. 总体结构

项目目录：`src/AncientEventMod1_DevouringVoid`；ModId：`DevouringVoid`。

```text
DevouringVoid.dll                ← 入口：内容注册 + 补丁
└─ DevouringVoidCode/
   ├─ Entry.cs                   Mod 初始化（RitsuLib content pack）
   ├─ Models/Ancients/           DevouringVoid（AncientEventModel，id DEVOURING_VOID）
   ├─ Models/Relics/             9 件先古遗物
├─ Models/Cards/              ParasiticUmbilical / DeathRay
   ├─ Models/Enchantments/       Devour
   ├─ Integration/               Harmony 补丁（意图、地图、奖励、扣血计时等）
   └─ Diagnostics/               正式版错误上报
```

- **不新增角色/地图/敌人**，因此不需要改 `ModelDb` 之外的注册点。
- 依赖只有 **RitsuLib**（0.6.18）；不引入 JmcModLib。
- 全部逻辑为 C#，无原生库、无 `DllImport`、无运行时加载 DLL/PCK（工坊红线 §12.4）。

---

## 2. 内容注册

用 RitsuLib 的 `ModContentPackBuilder` 一次性注册：

| 内容 | 注册入口 |
|---|---|
| 先古之民（限定 act 3） | `pack.ActAncient<Glory, DevouringVoid>()` |
| 9 件遗物 | `pack.Relic<T>()` × 9 |
| 2 张卡 | `pack.Card<T>()` × 2 |
| 1 种附魔 | `pack.Enchantment<Devour>()` |

> `ActAncient<TAct, TAncient>()` 会把类型挂到 `ActModel.AllAncients` 的追加目录，并经过
> `ModAncientActValidityFilter` 过滤；`ActModel.GenerateRooms` 抽池时自动包含。
> 参考实现：`tools\decompiled\ritsulib2\rt\STS2RitsuLib.Content\ModContentRegistry.cs`
> （`RegisterActAncient` / `AppendActAncients`）。

**注册顺序**：先 `Enchantment` / `Card` / `Relic`，再 `ActAncient`（先古要引用遗物）。

### 2.1 为什么用 ActAncient 而不是 SharedAncient

- `SharedAncient` 只分给 **act 2 及以后**（`RunManager.GenerateRooms` 里 `State.Acts.Skip(1)` 切子集），act 1 永远拿不到。
- 我们要"**只在 act 3**"，用 `ActAncient<Glory, ...>()` + `IsValidForAct(act) => act.Index == 2` 双重限定最直接。

---

## 3. 先古之民事件模型

```text
DevouringVoid : ModAncientEventTemplate
    ├─ IsValidForAct(act) => act.Index == 2          // 只进第三层
    ├─ GenerateInitialOptions()   // 三组各抽 1，共 3 个
    ├─ DefineDialogues()          // 基类默认从 ancients 表装配
    └─ AncientPresentationAssetProfile
         ├─ MapIconPath / MapIconOutlinePath
         ├─ RunHistoryIconPath / RunHistoryIconOutlinePath
         └─ 背景：CustomBackgroundScenePath（AssetProfile.BackgroundScenePath）
                   → 一个最小 .tscn（TextureRect 铺满）包住 1024×576 房间背景图
                   → 走 RitsuLib 的 EventBackgroundScenePatch
                   → 也可改用 StageProcedural 程序化舞台（二选一，实现时定）
```

已核实的基类能力（`ModAncientEventTemplate`）：

- `ModOptionKey(page, option)` / `InitialOptionKey(option)`：选项文案键生成。
- `CreateModRelicOption<T>()` / `CreateModRelicOption(relic, onChosen, page)`：给遗物并结束事件。
- `DefineDialogues()` 默认调 `AncientDialogueLocalization.BuildDialogueSetForModAncient(id)`：从 `ancients` 表读对话，**不需要手写 `AncientDialogueSet`**。

### 3.1 三个选项"每组各抽 1"

```text
poolTentacle  = [DevouringTentacle, CrawlingUmbilical, ElderAfterbirth]
poolCosmic    = [AberrantConstruct, AccretionEnergy, SupergravityCore]
poolInfluence = [MysteryDebris, MaddeningEcho, BlindSeed]

每次进入：三个池各 base.Rng.NextItem(pool) → 得到 3 个选项
```

- 随机数必须走 `base.Rng`（事件自身 Rng，已由引擎同步）。
- 不要用 `System.Random` / `Guid`，会破坏联机一致性与回放。

### 3.2 遗物允许性

- `AncientEventModel.AllowedOptions(...)` 会过滤掉当前模式禁止的遗物；我们**跟随该过滤**，不要绕过（否则会破坏 `IsAllowed` 约定）。

---

## 4. 逐件实现映射

### 4.1 噬灭之触（拾取时攻击/技能牌附魔）

```text
DevouringTentacle : RelicModel
    override bool HasUponPickupEffect => true
    override async Task AfterObtained()
        var ench = ModelDb.Enchantment<Devour>().ToMutable();
        foreach (var card in Owner.Deck.Cards)
            if ((card.Type == CardType.Attack || card.Type == CardType.Skill)
                && ench.CanEnchant(card))
                CardCmd.Enchant(ench, card, 1);
```

- 附魔实例必须 `ToMutable()`。
- `CardCmd.Enchant` 在 `CanEnchant` 为 false 时会 **抛异常**，必须先判。
- **2026-12-16 平衡调整**：只处理 `CardType.Attack` / `CardType.Skill`；能力牌（Power）不附魔。状态/诅咒/任务牌原本就被 `CanEnchant` 排除。
- 纯确定性操作、无随机，联机天然一致；一次性写入牌组，存档由 `SerializableCard.Enchantment` 自动持久化。

**重放 1 的实现**（`Devour : ModEnchantmentTemplate`）：

```text
override void OnEnchant()        => Card.AddKeyword(CardKeyword.Exhaust);
override int EnchantPlayCount(n) => n + 1;       // 对应原版 Spiral
```

> ⚠ `CardKeyword` 里**没有 Replay**，只有 `Exhaust / Ethereal / Innate / Unplayable / Retain / Sly / Eternal`。
> 重放数 = `CardModel.BaseReplayCount` + `ExtraReplayThisTurn` → `EnchantmentModel.EnchantPlayCount` → `GetEnchantedReplayCount()`。

**"未被附魔"的判定不要自己写**：`EnchantmentModel.CanEnchant` 基类已排除

- `CardType.Status(4)` / `Curse(5)` / `Quest(6)`；
- 牌库中带 `Unplayable` 的牌；
- 已有附魔且 `IsStackable == false` 的牌。

### 4.2 诡异脐带 + 寄生脐带

> ✅ 2026-12-15 代码已写完（未进游戏验证）。实际实现以代码为准，下面更新为与代码一致。

**遗物**

```text
CrawlingUmbilical : RelicModel
    [SavedProperty] public int StrengthStacks    // 跨战斗累计，壶铃 Girya 模式；ShowCounter=true, DisplayAmount=StrengthStacks
    public void AddStrengthStacks(int amount=1)  // 寄生脐带触发时调用
    override async Task BeforeCombatStart()
        Flash();
        // 1. 新生成一张寄生脐带放进抽牌堆（同原版 TeaOfDiscourtesy；牌组里没有这张牌）
        CardPileCmd.AddToCombatAndPreview<ParasiticUmbilical>(Owner.Creature, PileType.Draw, 1, Owner, CardPilePosition.Random);
        // 2. 把已累计的力量重新挂上（值 > 0 时）
        if (StrengthStacks > 0) PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, StrengthStacks, Owner.Creature, null);
```

参照 `Girya`：跨战斗"永久"力量没有原生 Power，必须存遗物计数、每场战斗重挂。

**卡（状态牌）**

```text
ParasiticUmbilical : CardModel
    构造：base(-1, CardType.Status, CardRarity.Status, TargetType.None)
    CanonicalKeywords = { CardKeyword.Unplayable }              // 2026-12-15：去掉 Ethereal
    MaxUpgradeLevel = 0                                         // 普通升级不可用；自己的假升级见下
    CanonicalVars = { new HpLossVar(3m) }                       // 描述用 {HpLoss:diff()}
    private const int MaxFakeUpgradeLevel = 2;                  // 2026-12-16：假升级上限 +2
    private int _upgradeLevel;                                  // 假升级等级（同 Wither）
    override string Title => base.Title + (_upgradeLevel > 0 ? $"+{_upgradeLevel}" : "")
    override string? CustomPortraitPath => 0 级原图 / +1 用 _1 / +2 用 _2
        // 走 RitsuLib 的 CustomPortraitPath（CardPortraitPathPatch 会优先用它）
    public void FakeUpgrade()
    {
        if (_upgradeLevel >= MaxFakeUpgradeLevel) return;
        _upgradeLevel++;
        DynamicVars.HpLoss.UpgradeValueBy(3m);
    }
    override bool HasTurnEndInHandEffect => true;
    protected override async Task OnTurnEndInHand(ctx)
        await CreatureCmd.Damage(ctx, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, null);  // 失去生命值（不是伤害、不扣上限）
        Owner.Relics.OfType<CrawlingUmbilical>().FirstOrDefault()?.AddStrengthStacks(1);
        await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, 1m, Owner.Creature, this);
        FakeUpgrade();                                           // 触发一次后本牌升级
```

- 模板照原版 `Burn`（状态牌 + 不可打出 + 回合结束在手中）。
- **只有手牌里的牌会被 `OnTurnEndInHand` 调用**，天然满足"没抽到的不触发"。
- **2026-12-15 改版**：去掉虚无（`Ethereal`），失去 2 点生命上限 → 失去 3 点生命值（每 +1 级多 3；**2026-12-16 加上限 +2**，生命损失最高 9），
  触发一次后这张牌假升级（参考原版「凋萎」`Wither`：`MaxUpgradeLevel=0` + `FakeUpgrade()` + `Title` 加 `+N`）。
  到 +2 后再触发：仍失去 9 点生命并 +1 力量，但 `FakeUpgrade()` 直接返回、不再升级。
  每战由遗物新生成的牌是 canonical 新实例 → 永远从 0 级开始。
- 不再有虚无：效果结算完正常进弃牌堆，本场战斗内可再被抽到（于是能多次升级）。
- **2026-12-15 晚：删除复制效果**（不再 `CreateClone` / 往抽牌堆加复制）；原 R2（复制是否继承词条/附魔）随之不再适用，已从风险表删除。
- 卡图（2026-12-15 晚新增升级版素材；2026-12-16 上限 +2）：0 级 `umbilical_parasite.png`、+1 `umbilical_parasite_1.png`、+2 `umbilical_parasite_2.png`；
  走 RitsuLib 的 `CustomPortraitPath`（`CardPortraitPathPatch` 前缀优先用它，覆盖 `CardModel.PortraitPath`）。
  `CardAllPortraitPathsPatch` 会读 `CustomPortraitPath` → 按当前等级预加载；升级后的图在需要时由 `AssetCache` 按需加载（会打 `Asset not cached` 警告，不致命）。

### 4.3 旧日胞衣

```text
ElderAfterbirth : RelicModel
    override async Task AfterObtained()               // 拾取时
        await CreatureCmd.LoseMaxHp(ctx, Owner.Creature, 15, null);   // 2026-12-16：9 → 15
    override async Task BeforeCombatStart()
        await PowerCmd.Apply<IntangiblePower>(ctx, Owner.Creature, 1, Owner.Creature, null);
        await PowerCmd.Apply<RegenPower>(ctx, Owner.Creature, 4, Owner.Creature, null);   // 2026-12-16 追加
```

- `IntangiblePower` 只改 `ModifyHpLostAfterOsty`（每次生命损失最多 1），层数衰减交给通用 Power 机制。
- `RegenPower`：原版「再生」，回合结束回血并减 1 层；2026-12-16 起旧日胞衣开战给 4 层再生。
- 需实测确认"1 层 = 整回合"还是"1 层 = 一次"（R3）。

### 4.4 异形构造体

```text
AberrantConstruct : RelicModel
    override async Task AfterCardPlayed(ctx, CardPlay cardPlay)
        if (cardPlay.Card.Owner != Owner) return;
        if (cardPlay.Resources.EnergySpent < 3) return;        // 实际打出费用
        var candidates = 手牌里还没有被本场战斗改成 0 费的牌;
        if (!candidates.Any()) return;
        var target = Owner.RunState.Rng.CombatCardSelection.NextItem(candidates);
        target.EnergyCost.SetThisCombat(0);                     // 2026-12-16：持续到本场战斗结束
```

- "实际打出费用"用 `CardPlay.Resources.EnergySpent`（`ResourceInfo` 结构）。
- 改费 API：`EnergyCost.SetThisTurn(0)` / `SetThisCombat(0)` / `SetUntilPlayed(0)`。
- **2026-12-16**：持续时间从本回合改为**本场战斗**；仍只改能量费用（`SetThisCombat(0)`），不改星费；选牌优先级仍照 MummifiedHand。
- 随机选择必须用 `RunState.Rng` 的某个流。

### 4.5 极聚化能量 + 死光

```text
AccretionEnergy : RelicModel
    override async Task BeforeCombatStart()
        for (int i = 0; i < 2; i++) CardPileCmd.Add(DeathRay mutable, PileType.Hand);

DeathRay : CardModel
构造：base(0, CardType.Skill, CardRarity.Ancient, TargetType.None)      // 2026-12-16：Attack → Skill
    CanonicalKeywords = { CardKeyword.Retain, CardKeyword.Exhaust }
    OnPlay:
        CreatureCmd.Damage(ctx, Owner.Creature, 5, ValueProp.Unblockable, this, null);   // 失去生命值
        for (int i = 0; i < 3; i++)
            var c = 随机升级稀有攻击（限 Owner 的角色卡池）;
            CardCmd.ApplyKeyword(c, CardKeyword.Ethereal, CardKeyword.Exhaust);
            CardPileCmd.Add(c, PileType.Hand);
            c.EnergyCost.SetThisTurn(0);                    // 本回合免费
```

- "失去生命值"用 `ValueProp.Unblockable`（引擎注释：`Unblockable = HP loss like Poison`），不是 `LoseMaxHp`。
- **2026-12-16**：死光从攻击牌改为**技能牌**；其他效果不变，生成的随机稀有攻击牌仍是 `CardType.Attack`。
- 稀有攻击池：`CardRarity.Rare` + `CardType.Attack`，并**限定当前角色**（该角色所属 `CardPool`）。
  生成时 `ToMutable()` 后 `Upgrade()`，再按需 `ApplyKeyword`。
- "本回合免费"用原生 `EnergyCost.SetThisTurn(0)`；备选 RitsuLib `MarkCardFreeThisTurn`（多一层依赖，暂不用）。

### 4.6 超引力核心（2026-12-15 实现；2026-12-16 追加击破格挡触发）

```text
SupergravityCore : RelicModel
   常量 MaxReplaysPerCombat = 20
    Queue<CardModel> _pendingReplays          // 已 CreateDupe 好的复制牌
    int _replaysThisCombat; bool _flushing

    AfterDeath(ctx, creature, source, wasRemovalPrevented, deathAnimLength):
        if wasRemovalPrevented || source is null || source.Owner != Owner || source.Type != Attack: return
        if !creature.IsEnemy: return
        var enemies = source.CombatState.HittableEnemies; if enemies.Count == 0: return   // 无存活敌人不触发
        if _replaysThisCombat + _pendingReplays.Count >= 20: return
        _pendingReplays.Enqueue(source.CreateDupe(Owner))   // 击杀当下复制（此时 source 在 Play 堆，CreateClone 才合法）
        Flash()                                             // 入队时 Flash（每次击杀一次）

    AfterDamageGiven(ctx, dealer, result, props, target, cardSource):   // 2026-12-16 击破格挡
        if !result.WasBlockBroken || !target.IsEnemy: return
        if cardSource is null || cardSource.Owner != Owner || cardSource.Type != Attack: return
        // 与击杀共用 TryEnqueueReplay：HittableEnemies 检查、上限、CreateDupe + Flash
        TryEnqueueReplay(cardSource)

    AfterCardPlayedLate(ctx, cardPlay):
        if _flushing || cardPlay.Player != Owner || !cardPlay.IsLastInSeries || 队列空: return
        _flushing = true
        try while 队列非空:
            if (IsOverOrEnding || Owner.Creature.IsDead || 无存活敌人 || 已达上限): 清空队列; break
            replay = Dequeue(); _replaysThisCombat++
            await CardCmd.AutoPlay(ctx, replay, null)         // AnyEnemy 由 AutoPlay 随机选存活敌人
        finally _flushing = false

    BeforeCombatStart / AfterCombatEnd: 清空队列、次数归零、_flushing=false
```

- 为什么用 `AfterCardPlayedLate` 而不是在 `AfterDeath` 里打（R1）：击杀/死亡/战斗结束序列中不应嵌套打牌。
  `Hook.AfterCardPlayed` 在 `CardModel.OnPlayWrapper` 里、当前牌仍留在 Play 堆时调用；晚钩子 `AfterCardPlayedLate` 在所有
  `AfterCardPlayed` 之后。外层用 while 循环串行处理链，嵌套击杀只入队、不再递归进 `AutoPlay`。
- 用 `CreateDupe`（不是原牌）：原牌不动，复制牌结算完会进 Limbo/移除；允许同一原牌被重复重放。
- 目标传 `null`：`CardCmd.AutoPlay` 对 `AnyEnemy` 从 `CombatState.HittableEnemies` 用 run RNG 随机选目标；
  `AllEnemies` / `RandomEnemy` 走牌自身逻辑。
- 带"重放"的牌（`PlayCount > 1`，如被噬灭的牌）用 `cardPlay.IsLastInSeries` 等最后一次结算完再开始重放，避免打断牌自身重放顺序。
- **击破格挡（2026-12-16，实测后修正）**：不用 `AfterBlockBroken`，因为它只有 `breaker` 生物、拿不到攻击牌 `cardSource`；改用 `AfterDamageGiven` 的 `DamageResult.WasBlockBroken` + `cardSource`。`AfterDamageGiven` 在 `CreatureCmd.Damage` 的结果循环里、`Kill` 之前调用；**不做去重**：同一次攻击同时破盾并击杀时 `AfterDamageGiven` 与 `AfterDeath` 都入队（共 2 次重放）；多段攻击先破盾后击杀、全体攻击对每个目标/事件都分别触发。重放是新的复制牌，若再满足条件会继续连锁；直到 20 次上限。
- 上限：**每场战斗 20 次**（常量），达到后清空队列；`BeforeCombatStart` / `AfterCombatEnd` 都复位。
- 击杀来源：`source.Owner == Owner && source.Type == Attack` 且 `source` 不是被阻止的死亡；非攻击牌、遗物/能力来源不触发。

### 4.7 疑团碎屑

**地图：休息处 → 问号**

```text
MysteryDebris : RelicModel
    override bool HasUponPickupEffect => true
    override async Task AfterObtained()
        foreach (var p in Owner.RunState.Map.GetAllMapPoints())
            if (p.PointType == MapPointType.Rest) p.PointType = MapPointType.Unknown;
        RunManager.Instance.InvokeMapChanged(clearDrawings: true);
```

- `MapPoint.PointType` 是 `{ get; set; }`，`RunManager` 自己也这么改起点节点。
- 刷新 UI 必须调 `InvokeMapChanged`；`SerializableMapPoint.PointType` 会存档。
- **与黄金罗盘的区别**：罗盘是 `ModifyGeneratedMap` 返回整张新图 + `GenerateMap()` 重生成；
  我们是**就地改节点类型**，不改布局，更安全。
- 影响所有人（run 级共享数据）。

**补偿：每场战斗后随机给「休息」或「升级」中的**一个**

> 2026-12-14 设计变更：从"玩家二选一"改为**随机触发一个**。因此**不需要** `LinkedRewardSet`，
> 直接在钩子里用 RNG 抽一支分支即可。

```text
override async Task BeforeCombatRewardOffered(RewardsSet rewards, CombatRoom room)
    if (rewards.Player != Owner) return;
    // 用 run 级 rng，保证各端抽到同一个分支；用 Niche 这条“杂项”流，避免扰动地图/遭遇生成
    if (Owner.RunState.Rng.Niche.NextBool())
        { Flash(); await PlayerCmd.MimicRestSiteHeal(Owner, playSfx: false); return; }   // 休息分支：直接生效
    // 升级分支：直接随机升级牌库一张（不进奖励列表）
    var target = 优先 CurrentUpgradeLevel==0 的 IsUpgradable 牌（用 RunState.Rng.Niche 抽）
    if (target == null) { 退回休息 } else { Flash(); CardCmd.Upgrade(target); }
```

- ✅ 2026-12-15 代码已写完（未进游戏验证）：实现选择**不往 RewardsSet 加 Reward、直接在钩子里生效**
  （与 implementation-plan T15 一致：`BeforeCombatRewardOffered` 里随机挑分支后直接休息/升级）。
  早期稿里的 `RestRecoveryReward` / `RandomUpgradeReward` 自定义 Reward 方案**没有采用**。
- 钩子：`BeforeCombatRewardOffered(RewardsSet rewards, CombatRoom room)`（原生；每场战斗结束奖励生成后触发）。
- **随机数必须走 `RunState.Rng.*`**：这是联机一致性的硬要求；实现用 `RunState.Rng.Niche` 选分支和选牌
  （用 `Niche` 而不是 `UpFront`/`CombatCardSelection`，避免扰动地图/遭遇生成和战斗内选择流）。
- **休息奖励走原生休息逻辑**：`PlayerCmd.MimicRestSiteHeal(Owner, playSfx: false)`
  → 内部 `HealRestSiteOption.ExecuteRestSiteHeal(player, isMimicked: true)`，
  会依次走 `Hook.ModifyRestSiteHealAmount`（**枕头 `RegalPillow` 的 +15 生效**）、
  `Hook.AfterRestSiteHeal`（枕头闪光/结算）、`Hook.ModifyRestSiteHealRewards`。
  这正是原版 `DenseVegetation` 等事件"模拟休息"的官方做法。
  ⚠ 它内部会 `RewardsCmd.OfferCustom` 再弹一层奖励。**2026-12-16 实测**：持有「小邮箱」时休息 → 小邮箱加 2 个 `PotionReward` → 先弹一个独立的「搜刮！」奖励界面（只有两瓶药水 + 跳过），按「跳过」后才进入正常战斗战利品；不并入同一列表（本次只验证了跳过路径；详见 test-plan H16 / lessons §34）。若以后要合并进主战利品列表，需要改这段联动实现。
- **升级分支**（直接升级，不走奖励界面）：
  ```text
  候选 = Owner.Deck.Cards.Where(c => c.IsUpgradable)
  优先 = 候选.Where(c => c.CurrentUpgradeLevel == 0)   // 有些牌可多次升级，先挑没升过的
  target = (优先.Count > 0 ? 优先 : 候选)[Owner.RunState.Rng.Niche.NextInt(count)]
  CardCmd.Upgrade(target)                              // 默认 HorizontalLayout，带原版升级 VFX
  候选为空时退回休息分支（保证每场战斗都有补偿；2026-12-15 实现时补的口径）
  ```

### 4.8 癫狂回响

> ✅ 2026-12-15 代码已写完（未进游戏验证）。**设计稿里的 `ctx.LastInvolvedModel is CardModel` 不成立**：
> `Hook.AfterCardDrawn` 在调用本遗物前会把本遗物 `PushModel` 到上下文栈顶，此刻 `LastInvolvedModel` 是遗物自己。
> 实际实现改用 `IsCardEffectDraw()`（见下）。

```text
MaddeningEcho : RelicModel
    private bool _triggeredThisTurn;

    override Task AfterSideTurnStart(side, participants, combatState)
        if (side == Owner.Creature.Side && participants.Contains(Owner.Creature))
            { _triggeredThisTurn = false; Status = RelicStatus.Active; }   // 可触发脉冲

    override async Task AfterCardDrawn(ctx, CardModel card, bool fromHandDraw)
        if (_triggeredThisTurn || fromHandDraw || card.Owner != Owner) return;
        if (!IsCardEffectDraw(ctx)) return;                  // 只认"牌的效果"
        _triggeredThisTurn = true;
        Flash(); Status = RelicStatus.Normal;
        var drawn = await CardPileCmd.Draw(ctx, 2, Owner);
        foreach (var c in drawn)
        {
            c.EnergyCost.SetThisTurn(Owner.RunState.Rng.CombatEnergyCosts.NextInt(4));
            NCard.FindOnTable(c)?.PlayRandomizeCostAnim();
        }

    bool IsCardEffectDraw(ctx)
        if (ctx is BranchingPlayerChoiceContext b) return b.Source is CardModel;  // Branching 不 push Source
        var stack = ctx.ModelStack;                                   // 栈顶 = Hook 刚 push 的 this
        return stack 的第 2 个元素 is CardModel;                       // 它下面的才是发起抽牌的模型
```

- "谁引起的抽牌"：`PlayerChoiceContext.ModelStack`（栈顶是 Hook 推入的当前监听者，往下才是原因）；
  `BranchingPlayerChoiceContext` 另看 `Source`。
- 原生先例：`Slither` 附魔（`SetThisCombat` + `Rng.CombatEnergyCosts.NextInt(4)` + `PlayRandomizeCostAnim()`）。
- 我们用 `SetThisTurn`（本回合）。
- 额外抽的 2 张不再递归触发（`_triggeredThisTurn` 已置位）。
- 战斗结束 `AfterCombatEnd` 复位 `_triggeredThisTurn` 与 `Status`。

### 4.9 盲目之种

> 2026-12-14 设计变更：不再是"攻防 ×2"，改为 **攻击无视格挡 + 免疫虚弱**；2026-12-16 追加 **免疫脆弱/易伤**。

**攻击无视格挡**

引擎的伤害类型由 `ValueProp` 决定：`Unblockable = HP loss like Poison`（不吃格挡）。
且 `IsPoweredAttack()` 只要求 **有 `Move` 且没有 `Unpowered`** —— 所以 `Move | Unblockable`
仍然算"被强化的攻击"（力量、虚弱等修正照常参与），只是绕过格挡。这正是我们要的语义。

```text
Integration/BlindSeedPatches.cs：Harmony prefix 目标 = CreatureCmd.Damage 的 8 参核心重载
    Prefix(Creature? dealer, ref ValueProp props)
    条件：dealer?.Player 存在 && dealer.Player.Relics 里有 BlindSeed
          && props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered)
    动作：props |= ValueProp.Unblockable
    只改自家攻击（攻击牌的 Move 伤害），不碰敌人伤害、不碰毒/遗物等 Unpowered 伤害；
    保留 Move，所以力量/虚弱与 IsPoweredAttack() 语义不变。
```

> 引擎**没有**"跳过格挡"的 hook（`AbstractModel` 只有 `ModifyPreBlockDamageTarget` /
> `ModifyUnblockedDamageTarget` 这类重定向），所以这里必须用 patch，不能纯钩子实现。

**免疫虚弱、脆弱、易伤**

原生就有拦截点：`TryModifyPowerAmountReceived(canonicalPower, target, amount, applier, out modifiedAmount)`，
并且 `Hook.ModifyPowerAmountReceived` 会把返回 true 的监听者收进 `receivedModifiers`，随后调用
`AfterModifyingPowerAmountReceived(power)`（RuinedHelmet / ArtifactPower 就是这么用的）。

```text
override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target,
                                           decimal amount, Creature? applier, out decimal modifiedAmount)
    modifiedAmount = amount;
    if (canonicalPower is not (WeakPower or FrailPower or VulnerablePower)
        || target != Owner.Creature || amount <= 0m) return false;
    modifiedAmount = 0m; return true;

override Task AfterModifyingPowerAmountReceived(PowerModel power)
    if (power is WeakPower or FrailPower or VulnerablePower) Flash();   // 归零的同时触发遗物反馈
    return Task.CompletedTask;
```

注意参数是 **canonical power**（不可变原型），判断类型用 `is WeakPower or FrailPower or VulnerablePower`，不要拿 `Id` 比字符串。
因为 `AfterModifyingPowerAmountReceived` 只在 TryModify 返回 true 时才收到；这里再判一次类型更稳。
效果：施加给玩家的虚弱/脆弱/易伤数量归零（不会挂上），同时遗物 `Flash()`；已有的对应状态不会被清（正常获取遗物时不在战斗）。

**意图 → 问号**

- 原版**已有** `UnknownIntent`（`IntentType.Unknown`，贴图 `atlases/intent_atlas.sprites/intent_unknown.tres`，前缀 `UNKNOWN`）；
  另有 `HiddenIntent`（无贴图、无 hover tip）。我们用 `UnknownIntent`。
- 实现（`Integration/BlindSeedPatches.cs`）：
  - `NIntent.UpdateIntent(AbstractIntent intent, ...)` 的 Harmony prefix：`ref AbstractIntent intent`；`owner.IsEnemy` 且
    `LocalContext.GetMe(owner.CombatState)` 的 Relics 里有 BlindSeed → `intent = new UnknownIntent()`；
  - `NIntent.OnHovered()` 的 Harmony prefix：本地玩家（`LocalContext.GetMe(CombatManager.Instance.DebugOnlyGetState())`）
    持有遗物时返回 false，直接跳过原方法（不显示意图说明）；
  - `Creature.HoverTips` 的 getter 补丁：本地玩家持有遗物且是敌人时，丢掉"真实意图的 hover tips"，只保留 `Powers` 的提示
    （否则悬停敌人本体仍会从 `Creature.HoverTips` 里漏出意图）。
- 纯客户端表现层，不影响联机同步与确定性（敌人实际 `NextMove.Intents` 不改）。

---

### 4.10 遗物反馈：头顶图标（`Flash`）与遗物栏脉冲（`RelicStatus.Active`）

> 2026-12-15 调研原版 `RelicModel` / `Player` / `NRelicInventoryHolder` / `NRelicFlashVfx` 得出。
> 设计口径：**遗物的效果必须挂在遗物模型自己的钩子上**，这样触发时才能用 `Flash()` 报出来；
> 有"可触发阶段"的再用 `RelicStatus.Active` 让遗物栏脉冲。

**A. 人物头顶浮现的透明图标 = `RelicModel.Flash()`**

- `Flash()` 等于 `Flash(new[]{ Owner.Creature })`，触发 `RelicModel.Flashed` 事件。
- `Player.OnRelicFlashed(relic, targets)`：播放 `relic.FlashSfx`（默认 `event:/sfx/ui/relic_activate_general`），
  然后对每个 target 执行 `target.GetVfxContainer()?.AddChildSafely(NRelicFlashVfx.Create(relic, target))`。
  `NRelicFlashVfx`（`res://scenes/vfx/relic_flash_vfx.tscn`）把遗物图标画 3 层/叠加约 1 秒后淡出——就是"头顶透明图标"。
- `NRelicInventoryHolder.OnRelicFlashed` 也会在遗物栏上方播一次 `DoFlash()` 粒子（用 `relic.Icon`）。
- 用法：**在效果真正生效的那个钩子里调 `Flash()`**；要闪多个目标用 `Flash(IEnumerable<Creature>)`。
  `ShouldFlashOnPlayer` 默认 true（原版 `MawBank` 是 false 的例子）——false 时没有头顶 VFX，但遗物栏粒子仍会播。
- 例 `Fiddle`（小提琴）：`ShouldDraw` 在你的回合返回 false → `CardPileCmd.DrawInternal` 里
  `Hook.ShouldDraw` 拿到拦截者（这件遗物）→ `Hook.AfterPreventingDraw(combatState, modifier)` →
  只调该 modifier 的 `AfterPreventingDraw()` → Fiddle 在那里 `Flash()`。所以"被它挡住抽牌"时才浮现。
- 原版拾取类遗物**基本不在 `AfterObtained` 里调 `Flash()`**（它们用 `NCardEnchantVfx`、卡牌预览、卡组选择等专用表现）。
  我们目前 `噬灭之触` / `旧日胞衣` 的 `AfterObtained` 也调了 `Flash()`——事件房间没有战斗角色 VFX 容器，
  预计只会播遗物栏粒子/音效；不影响战斗内反馈，保留与否待定（见 §4.10 的落点表）。
- 常驻规则型遗物（没有"触发瞬间"）只在触发时 `Flash()`，不设定状态（如 Fiddle、`BiiigHug.AfterShuffle`）。

**B. 遗物栏闪烁 = `RelicModel.Status = RelicStatus.Active`**

- `RelicStatus`：`Normal` / `Active` / `Disabled`。setter 会触发 `StatusChanged`；
  `NRelicInventoryHolder.RefreshStatus` → `RelicModel.UpdateTexture(icon)` 设置图标 shader：
  - `Active` → `_pulse = 1` → 遗物栏图标脉冲/闪烁（“可触发”）
  - `Normal` → `_pulse = 0`
  - `Disabled` → `_isUsed = 1`，且 `RefreshStatus` 把图标 `Modulate` 成 `#808080`（已用尽/失效变灰）
- 语义：**“下一次相关时机我会生效”**（armed），不是“正在生效”。生效时通常是 `Flash()` + 改回 `Normal`；
  “每场/每回合一次”的用 bool / `Disabled` 记录是否已用。
- 例：
  - `PaelsEye`（佩尔之眼）：己方回合开始且本场未用过 → `Active`；第一次打牌 → `Normal`；
    真正触发（`AfterTakingExtraTurn`）→ `Flash()` + `Normal` + 标记已用；`AfterCombatEnd` 复位。
  - `Vambrace`（臂甲）：`BeforeCombatStart` → `Active`；翻倍真的触发时（`AfterModifyingBlockAmount`）→ `Flash()` + `Normal`；
    `AfterCombatEnd` 复位。
  - 其他：`StoneCalendar`（第 7 回合开始 Active、回合结束 Normal）、`ArtOfWar`（能量重置 Active、打出攻击后 Normal）、
    `MeatOnTheBone`（血量达标时 Active、战后治疗 Normal）。

**C. 本 Mod 落点**

| 遗物 | 触发时 `Flash()` | `Active`（可触发） |
|---|---|---|
| 噬灭之触 | `AfterObtained`（现有） | — |
| 诡异脐带 | `BeforeCombatStart` 加入寄生脐带时（现有）；T12 的 +1 力量计数挂在它身上（`StrengthStacks`） | — |
| 旧日胞衣 | `AfterObtained`、`BeforeCombatStart`（现有） | — |
| 异形构造体 | `AfterCardPlayed` 真正触发时（现有） | —（每次 ≥3 费都触发，没有“用过就没了”的 armed 状态；与 Fiddle 同类。可选：手牌里有可打出的 ≥3 费牌时闪，但不是原版模式） |
| 极聚化能量 | `BeforeHandDraw` 加 2 张死光时（现有） | — |
| 超引力核心 | 击杀触发 / 击破格挡触发（2026-12-16 追加）、入队自动打出时（T16 实现时加） | — |
| 疑团碎屑 | 战后补偿真正触发时（T15 实现时加） | — |
| 癫狂回响 | 首次卡牌效果抽牌触发、额外抽 2 张时（T13 实现时加） | **本回合尚未触发前 Active**；触发后 Normal；下回合再 Active；战后复位（PaelsEye 式） |
| 盲目之种 | —（常驻被动，无触发瞬间） | — |

> 注意：`Status` / `Flash()` 都是**遗物模型自己的状态**，由遗物钩子置位/触发；
> 不要让卡牌或附魔去替遗物做（否则遗物收不到钩子，也不会闪）。

### 4.11 强制开关：Act3 先古（主机权威同步）

```text
DevouringVoidSettings（Entry.Initialize 调用 RegisterSettingsPage）
    ├─ RitsuLibFramework.RegisterModSettings(ModId, page => ...)
    ├─ AddSection("features").AddToggle("force_act3_ancient", label, binding, description)
    ├─ binding = ModSettingsBindings.Callback<bool>(..., getter, setter, Save, SaveScope.Global)
    ├─ 持久化：user://DevouringVoid/settings.txt（"true"/"false"，默认 false；启动时 eager load）
    └─ ShouldForceAct3Ancient:
          Client → hostSyncedForce（只认主机广播）
          Host   → localForce && !hostSyncFailed
          Single → localForce

ForceAncientHostSync
    RitsuLibSidecarSyncMessages.Descriptor(ForceAncientSyncMessage { bool Enabled })
      ModuleId=DevouringVoid, MessageKey="force_act3_ancient"
      ShouldBuffer=false, Mode=Reliable, FailurePolicy=Required,
      BroadcastScope=AllConnectedPeers, DispatchLocalOnBroadcast=false, ShouldBroadcast=false
    BroadcastHostForce(lobby.NetService, host local setting)   // host only

Patches
    StartRunLobby.BeginRunForAllPlayers Prefix (only Host):
        BeginHostRunSync()
        if !BroadcastHostForce(...): MarkHostSyncFailed()   // 同步失败则主机也不强制，避免单边
    StartRunLobby.InitializeFromMessage Prefix (client join):
        ResetHostSync()                                      // 清掉上一局/大厅的值
    [HarmonyPatch(typeof(ActModel), "GenerateRooms",
        new[] { typeof(Rng), typeof(UnlockState), typeof(bool), typeof(bool) })]
    Postfix(ActModel act):
        if ShouldForceAct3Ancient && act.Index == 2:
            act.GetRoomsDebug().Ancient = ModelDb.AncientEvent<DevouringVoid>()
```

- RitsuLib 0.6.18 的模组设置页入口是 `RitsuLibFramework.RegisterModSettings`；值绑定用 `ModSettingsBindings.Callback`，设置页中显示为开关（`ModSettingsToggleControl`）。
- **构建范围**：`DevouringVoidSettings.cs`、`ForceAncientHostSync.cs`、`ForceAncientSettingPatch.cs` 与 Entry 的注册调用保留在 1.0.1+ 发布构建中；开关属于可用的功能，不是测试脚手架。调试 Info 日志与摄影用 console 命令仍不包含在发布构建。
- `ActModel.GenerateRooms` 末尾会把先古 roll 到 `_rooms.Ancient`；postfix 在之后覆盖即可。`RoomSet.Ancient` 有公开 setter，`GetRoomsDebug()` 返回该 `RoomSet`。
- **时机限制**：`RunManager.GenerateRooms` 在开新局时一次性为所有幕生成房间（含先古）；所以开关只对**开新局**生效，已有 run 不追溯。关闭时走原版随机池（本模组仍按正常概率出现）。
- **主机权威（2026-12-16 晚实现，参考 RelicTrade 的 Sidecar 广播）**：`LobbyBeginRunMessage` 本身不含本开关/Ancient；我们在 `StartRunLobby.BeginRunForAllPlayers` 之前，用 RitsuLib Sidecar 按 `AllConnectedPeers` 广播主机的开关值。客户端在 `InitializeFromMessage` 时清空旧值，收到广播后只采用主机值；`GenerateRooms` postfix 在客户端不再读本地 `settings.txt`。广播用 `Required`；若主机不能发到所有玩家，主机也放弃本次强制，避免单边。
- **单机/多人**：单机仍由本地开关决定；多人主机用主机值，客户端本地开关只影响单人。广播在 `LobbyBeginRunMessage` 之前发出；实测客户端日志为 `host sync received` → `generate role=Client local=False force=True`，且在 `Received LobbyBeginRunMessage` 之前。
- **限制**：只覆盖开局时已连接的玩家；开局后才加入/重连的玩家不会收到这一次广播（未做 late-join 重发）。测试时同一台机器上的两个测试副本共享一个 `user://DevouringVoid/settings.txt`，通过“先启动主机并缓存、再改文件启动客户端”制造了 host/client 本地值不同的场景。
- 实测（2026-12-16 晚，`2026-12-16-host-sync`）：单机 on → 第 3 幕 `EVENT.DEVOURING_VOID_EVENT_DEVOURING_VOID`；2 人 host on/client local off → 主机与客户端均强制，客户端日志 `local=False force=True`；2 人 host off/client local on → 主机与客户端均不强制，客户端日志 `local=True force=False`。测试后开关恢复 false，游戏已停止。

**第二问号事件开关（1.1.0，正式功能）**

- 设置项 `force_second_unknown_event` 也在 `AddSection("features")` 中，默认关闭；与 Act3 开关共用同一 DTO/广播（`ForceAncientSyncMessage` 新增 `ForceSecondUnknown`），客户端仍只采用主机值。
- 不改地图拓扑。`UnknownMapPointOdds.Roll` prefix 在本幕先前未知房间数为 1（即第二个 `?`）且目标事件 `IsAllowed` 时返回 `RoomType.Event`；`ActModel.PullNextEvent` prefix 在相同条件下直接返回本幕目标（Act1 `MadCultist` / Act2 `ArchaeologicalRuins`）并记入 `VisitedEventIds`。
- 第一个 `?` 若也解析成事件，`PullNextEvent` prefix 会把目标事件移到 `events` 列表末尾，避免在第二个 `?` 前被消耗；Act2 仍检查所有玩家 `IsAllowed`。开关关闭时两个 patch 都直接放行原版逻辑。

---

### 4.12 第二阶段事件/卡/遗物（2026-12-18 已实现并实测主流程）

> 设计口径以 [../gameplay/phase-2-design.md](../gameplay/phase-2-design.md) 为准；本节只记录实现映射与引擎事实。

**事件注册与出现**

- 两个事件继承 `ModEventTemplate`；注册用 `ModContentRegistry.RegisterActEvent<Overgrowth, MadCultist>()` / `RegisterActEvent<Hive, ArchaeologicalRuins>()`（原版 Act1/Act2 类型）。
- **每局一次**不需要自建状态：`ActModel.PullNextEvent` 会调用 `RoomSet.EnsureNextEventIsValid`，后者跳过 `runState.VisitedEventIds` 中已见过的事件；`PullNextEvent` 成功后把事件 id 加入 `VisitedEventIds`。所有随机事件都按这个机制走。
- 每个已进入的事件会按玩家创建独立的 `EventModel` 实例（`Owner` 分别指向各玩家）；逻辑必须用 `Owner` / `player` 过滤，不能写死本地玩家。
- **背景/立绘**：原版普通事件 `eventbg` 是 1024×481（约 2.13:1）；本阶段统一 2K 16:9。Act1/Act2 均走 **`ModEventTemplate.AssetProfile.InitialPortraitPath`**（`res://images/bg_mad_cultist.png` / `bg_archaeological_ruins.png`，2048×1152），由默认事件布局的 `Portrait` 全屏显示；不需要自定义 `BackgroundScenePath`，也不需要复制默认布局场景。`eventbg` 的 2.13:1 仅作原版参照。
- Act2「考古遗迹」的前置：`IsAllowed(IRunState)` 检查每名玩家至少 2 张 `Type` 为 `Attack`/`Skill`/`Power` 的牌（0/X 费也算，类型之外不过滤）；不足时事件不进入事件池。Act1 无整事件门槛；无移除牌只禁用倾听选项。

**Act1「癫狂教徒」倾听（随机移除并显示动画）**

- 参考 `SlipperyBridge` 的循环结构，但不使用它的“非基础牌优先/预选展示”过滤；每次用 `EventModel.Rng.NextItem(牌组.Cards.Where(c => c.IsRemovable))`，然后 `CardPileCmd.RemoveFromDeck`。
- 不调用 `HoverTipFactory.FromCard`，不显示具体牌名；不要在选项生成时预选并展示。使用事件 Rng（`EventModel.Rng`）而不是 `System.Random`。
- 每次倾听 `CreatureCmd.Damage` 6 点（无格挡/不触发能力）并删 1 张；`RemoveFromDeck(card)` 使用原版删牌预览/动画，玩家能看到被移除的牌；事件进入 `LISTEN` 场景，显示「继续倾听 / 离开」；`SetEventState(PageDescription("LISTEN"), ...)` 继续循环，离开用 `SetEventFinished`。初始页为「倾听布道 / 夺取印记」（二选一）；若初始牌组没有可移除牌，倾听选项禁用，仍可选择夺取印记。倾听后不再出现夺取印记。
- **夺取印记**：`CreatureCmd.LoseMaxHp` 9 + `Owner.RunState.CreateCard<UnknownBrand>(Owner)` + `CardPileCmd.Add(..., PileType.Deck)`；随后直接 `SetEventFinished` 显示 `SEIZED` 叙事，**不再额外加离开选项**，只有「继续」回地图。初始「夺取印记」选项带 `HoverTipFactory.FromCard<UnknownBrand>()`，悬停解释未知烙印。

**Act2「阅读手稿」永久改牌**

- 事件类 `ArchaeologicalRuins`；`IsAllowed(IRunState)` 要求每名玩家牌组至少 2 张 `Attack/Skill/Power`。初始「阅读手稿 / 伸入裂缝」二选一；两分支完成后均 `SetEventFinished(PageDescription(...))`，无额外「离开」选项，只由「继续」回地图。
- 选牌用 `CardSelectCmd.FromDeckGeneric(Owner, new CardSelectorPrefs(prompt, 2), card => card.Type is Attack or Skill or Power)`；不要用 `FromDeckForUpgrade` / `FromDeckForRemoval`（会额外筛可升级/可移除）。
- 永久降费：只对非 X 费且有数值基础费用的牌调用 `CardEnergyCost.SetCustomBaseCost`；读取**当前基础费用**（不要把 `Canonical` 当成升级后的当前费用）后 -1、下限 0；0 费/X 费不降费。该方法注释要求谨慎使用，实现时只对明确可降的牌调用，并验证存档读回。
- 虚无：`card.AddKeyword(CardKeyword.Ethereal)`（牌在牌库中，持久化到实体卡牌）。两项都写回牌库；不要用 `SetThisCombat` / `SetThisTurn`。
- 事件前置是 Act2 的 `IsAllowed`，不在选项执行时再补“发现不足 2 张”。
- 实机：痛击 2→1、打击 1→0，两张都出现虚无；阅读完成后只显示 READ 叙事 +「继续」。

**事件选项的卡牌悬停提示**

- Act1「夺取印记」→ `UnknownBrand`；Act2「伸入裂缝」→ `Illusion`。
- 统一走 `EventCardHoverTips.For<T>()`：`HoverTipFactory.FromCardWithCardHoverTips<T>()`（卡牌预览 + 关键词）+ `new HoverTip(new LocString("cards", card.Id.Entry + ".title"), card.Description)`（卡名/说明文本兜底）。
- 实机用 TestPilot `hover` 分别验证：Act1 显示未知烙印卡牌预览 +「不能被打出」+ 卡名说明；Act2 显示幻象卡牌预览 +「永恒」「不能被打出」+ 卡名说明。不要只传单个 `FromCard<T>()`；此前该项在选项上未稳定显示。

**诅咒雕像（遗物）**

- 遗物继承 `ModRelicTemplate`，`RelicRarity.Event`；`AfterCardExhausted(choiceContext, card, causedByEthereal)` 中 `card.Owner == Owner` 时给 `card.AddKeyword(CardKeyword.Ethereal)`（只在本场战斗的牌实例；无需保存）。
- 结束回合自动出牌使用 `AfterAutoPostPlayPhaseEntered(choiceContext, player)`（与 `StampedePower` / `HowlFromBeyond` 相同），**不是** `AfterSideTurnEnd`；在玩家点击结束回合后、回合末虚无清理/手牌 flush 前。过滤 `player == Owner.Player`。
- 候选：`PileType.Exhaust.GetPile(Owner).Cards` 中 `Keywords.Contains(Ethereal)`、`Type is Attack or Skill`、`!Keywords.Contains(Unplayable)`；随机用 `Owner.RunState.Rng.CombatCardSelection.NextItem(...)`（与 Stampede 同流），然后 `CardCmd.AutoPlay(choiceContext, card, null)`。
- 原版 AutoPlay 行为：没有额外移除/复制；带 `Exhaust` 的牌按正常规则回到消耗堆，不带消耗的牌去弃牌堆。`Eidolon` 是从消耗堆批量 `AutoPlay` 的直接先例。
- 战斗开始时消耗堆为空（用户确认），不需要补标已有牌。
- 实机：打出死光进入消耗堆后，结束回合自动打出死光（额外 -5 HP 并生成牌），确认 AutoPlay 链路。

**幻象 / Illusion（诅咒）**

- `CardType.Curse`、`CardRarity.Curse`、`CardKeyword.Eternal`、`CardKeyword.Unplayable`，无费用；`MaxUpgradeLevel = 0`；不进入卡牌池。
- **仅在幻象被抽到时触发一次**：`AfterCardDrawn` 中检查 `card == this`，遍历当时手牌中的所有牌并随机费用；不要对其他牌被抽到的事件再随机化，也不要实现成“在手期间持续生效”。
- 费用用 `card.EnergyCost.SetThisTurnOrUntilPlayed(RunState.Rng.CombatEnergyCosts.NextInt(4))`（与 `ConfusedPower`/`Slither` 同流），跳过 X/无固定费用牌；视觉可调 `NCard.FindOnTable(card)?.PlayRandomizeCostAnim()`。同批抽牌中幻象之后抽到的牌不受影响。记录本次添加的 `LocalCostModifier` 引用；`AfterCardChangedPiles` 检测到幻象从手牌离开（弃牌/消耗）后移除这些 modifier 并刷新费用（Q11）。
- 实机：手牌抽到幻象后，原有手牌费用出现 0/2/3 等随机变化；HUD 显示幻象为不可打出。

**未知烙印 / 吞噬烙印**

- 未知烙印：`CardType.Quest` / `CardRarity.Quest` / `TargetType.None` / `Unplayable`，无费用，`MaxUpgradeLevel = 0`；参考 `Dowsing` 的任务牌模式。
- Act2 开始时（`AfterActEntered`，`Owner.RunState.CurrentActIndex == 1`）若仍在牌库：`PlayerCmd.CompleteQuest(this)`，然后创建 `DevouringBrand`、升级该副本，再 `CardCmd.Transform(this, replacement)`；参考 `Dowsing → Abundance`。正常只产出升级版；未升级 `DevouringBrand`（1 费）保留在模型库，供战斗中被降级时使用。
- 吞噬烙印：`CardType.Power` / `CardRarity.Event` / `TargetType.Self`；基础 1 费，升级 0 费；只作为事件/任务转化牌，不进随机牌池。
- 能力图标：`DevouringBrandPower` 继承 `ModPowerTemplate`，`PowerAssetProfile` 的 `IconPath/BigIconPath` 指向用户提供的 `res://images/powers/devouring_brand_power.png`（1024×1024 白底去背并缩放到 256×256）；否则会落到原版 `missing_power`。
- 能力触发：`AfterDamageGiven(choiceContext, dealer, result, props, target, cardSource)` 只在 `dealer == Owner`、`cardSource?.Type == CardType.Attack`、`target.IsEnemy` 时进入；每段伤害分别判断：
  - `result.BlockedDamage > 0` → 获得等量格挡；
  - `result.UnblockedDamage > 0` → 获得 1 层再生（`RegenPower`）；
  - 同一段同时有两者时两项都触发；每段伤害独立计算。遗物/能力/药水/非攻击来源不触发。
- 荆棘时序（用户确认接受）：`ThornsPower.BeforeDamageReceived` 在伤害前触发，而本能力的 `AfterDamageGiven` 在伤害后给格挡；单段攻击获得的格挡挡不住同段荆棘，多段攻击的前段格挡可挡后段荆棘。

**参考实现索引（补充）**

| 用途 | 参考 |
|---|---|
| 普通事件基类 | `ritsulib2/rt/STS2RitsuLib.Scaffolding.Content/ModEventTemplate.cs` |
| 事件单次出现 | `ActModel.PullNextEvent` / `RoomSet.EnsureNextEventIsValid` / `RunState.VisitedEventIds` |
| 隐藏随机删牌 | `SlipperyBridge`（结构）+ `TabletOfTruth.LoseMaxHpAndUpgrade`（隐藏随机） |
| 消耗堆自动出牌 | `Eidolon.OnPlay` |
| 结束回合自动出牌 | `StampedePower.AfterAutoPostPlayPhaseEntered` |
| 任务牌转化 | `Dowsing` / `Abundance` |
| 手牌随机费用 | `ConfusedPower` / `Slither`（`CombatEnergyCosts`） |
| 永久基础费用 | `CardEnergyCost.SetCustomBaseCost`（谨慎） |

---

## 5. 联机与存档

### 5.1 联机

- 先古抽取、选项生成、遗物获得、卡牌生成全部要**主机权威 + 各端同结果**：
  随机一律用 `RunState.Rng.*` 流，禁止 `System.Random` / `Guid` / 时间种子。
- 所有玩家必须装同版本 mod（内容 id 一致），否则 `ModelDb` 对不上。
- 「疑团碎屑」的地图改动是 run 级共享数据，符合"影响所有人"的设计。

### 5.2 存档

- 遗物/卡/附魔 id 会被写进 run 存档（`SerializableCard.Enchantment` 等）。
- **移除 mod 后读旧档会遇到缺失 id**（原版用 `Deprecated*` 类兜底，mod 侧只能尽量不崩）。
  已知且接受的限制，写进 README 的"卸载说明"。

---

## 6. 测试计划

| 层级 | 手段 |
|---|---|
| 单事件直达 | 开发控制台 `ancient DEVOURING_VOID` |
| 强制某选项 | `ancient DEVOURING_VOID <选项名片段>`（原版 `AncientConsoleCmd` 支持第二参数） |
| 遗物效果 | RitsuLib 调试面板（加/移除遗物、加附魔、改费） |
| 手牌/抽牌堆状态 | RitsuLib 调试面板 + TestPilot 眼手（读状态、截图） |
| 联机 | 主机 + 客机各起一份，验证抽取一致、地图一致、奖励各自结算 |
| 存档 | 事件中途存档/读档；卸载 mod 后读档（记录崩法，不承诺兼容） |

**必须先跑通的验证项**：

1. **R1**：`AfterDeath` 里延后 `AutoPlay` 的可行时机。
2. **R3**：1 层无实体到底是"整回合"还是"一次"。

---

## 7. 风险登记

| ID | 风险 | 影响 | 缓解 |
|---|---|---|---|
| R1 | `AfterDeath` 内 `AutoPlay` 破坏击杀结算时序（`Hook.cs` 注释明确"击杀/死亡/战斗结束序列中不应 yield"） | 超引力核心可能卡死或状态错乱 | 已按此实现：`AfterDeath` 只入队（`CreateDupe` + `Flash`），`AfterCardPlayedLate` + `IsLastInSeries` 时用 while 循环 `AutoPlay`，本场上限 20；实机待验 |
| R3 | 1 层无实体的衰减语义（整回合 vs 一次） | 旧日胞衣文案 | 实测后定文案，不改引擎 |
| R4 | 意图替换点是否唯一（还有 `NMultiplayerCardIntent` 等节点） | 盲目之种漏藏信息 | 2026-12-15 全局搜过：意图 UI 只有 `NIntent`；已补 `Creature.HoverTips` getter 过滤（敌人本体悬停）。`NMultiplayerCardIntent` 是多人出牌 UI，不显示敌人意图；实机待验 |
| R5 | 地图就地改节点后未刷新 / 存档不一致 | 疑团碎屑地图不生效 | `InvokeMapChanged` + 存档读档回归 |
| R6 | 死光一次加 3 张手牌 + 保留，可能撞手牌上限 | 卡丢失或异常 | 走 `CardPileCmd.Add` 的溢出处理，验证满手牌场景 |
| R7 | 自定义"休息"奖励的联机归属 | 补偿在多人下只给一人 | 奖励按 `Owner` 逐玩家结算，验证 2 人局 |
| R8 | 卸载 mod 读旧档 | 可能崩档 | 文档声明不兼容，不做兜底 |

---

## 8. 参考实现索引

| 要抄的东西 | 看这个 |
|---|---|
| act 3 先古 + 9 池抽 3 | `MegaCrit.Sts2.Core.Models.Events/Nonupeipe.cs` |
| 拾取时改地图 | `MegaCrit.Sts2.Core.Models.Relics/GoldenCompass.cs` |
| 状态牌 + 回合结束在手中 | `MegaCrit.Sts2.Core.Models.Cards/Burn.cs` |
| 给牌加词条 | `MegaCrit.Sts2.Core.Models.Cards/SculptingStrike.cs` |
| 附魔加词条 / 加重放 | `Models.Enchantments/Goopy.cs` / `Spiral.cs` |
| 抽牌时随机费 | `Models.Enchantments/Slither.cs` |
| 跨战斗永久力量 | `Models.Relics/Girya.cs` |
| 无实体 | `Models.Powers/IntangiblePower.cs` |
| 击杀来源 | `AbstractModel.AfterDeath(...)` + `Hook.AfterDeath(...)` |
| 加手牌 / 进牌堆 | `CardPileCmd.Add(...)` |
| 问号意图 | `MonsterMoves.Intents/UnknownIntent.cs` |
| 加额外战斗奖励 | `AbstractModel.BeforeCombatRewardOffered(...)` |
| RitsuLib 先古基类 | `ritsulib2/rt/STS2RitsuLib.Scaffolding.Content/ModAncientEventTemplate.cs` |
| RitsuLib 附魔基类 | `ritsulib2/rt/STS2RitsuLib.Scaffolding.Content/ModEnchantmentTemplate.cs` |
