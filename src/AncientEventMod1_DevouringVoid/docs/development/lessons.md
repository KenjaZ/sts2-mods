# 踩坑与已确认的引擎事实

> 只写"查过源码/实测过"的结论。每条都标来源，避免下一个人重复考古。
> 源码来源：`tools\decompiled\sts2_full`（游戏 0.115.0）、`tools\decompiled\ritsulib2`（RitsuLib 0.6.18）。

最后更新：2026-12-14

---

## 1. ❗ 回合结束与虚无：我曾判断错一次（已纠正）

**错误结论**：给「脐带寄生」这类"回合结束在手中"的牌加虚无没有用，因为 `CombatManager.DoTurnEnd` 里是
`if (HasTurnEndInHandEffect) ... else if (Ethereal) ...` —— 是 `else if` 分支，所以有回合结束效果的牌永远走不到虚无分支。

**正确结论**：虚无**有用**。回合结束是**两阶段**的：

1. `DoTurnEnd`：把有 `HasTurnEndInHandEffect` 的牌收集进 `turnEndCards`，其余的按 `Ethereal` 立刻消耗（这里才有那个 `else if`）。
2. `DoTurnEndCards` → `ResolveTurnEndCardEffects(card, ...)`：

```csharp
await CardPileCmd.Add(card, PileType.Play);
await card.OnTurnEndInHandWrapper(choiceContext);          // 先触发该牌的效果
return (!card.Keywords.Contains(CardKeyword.Ethereal))
    ? await CardPileCmd.Add(card, PileType.Discard...)
    : await CardCmd.Exhaust(choiceContext, card, causedByEthereal: true, ...);   // 再因虚无消耗
```

所以：**带回合结束效果的牌，先结算效果，再被虚无消耗** —— 这正是原版「灼烧被上虚无」的手感。

> 教训：这个引擎里"牌放进哪个列表"和"牌最终去哪"是两段逻辑，读一半会得出相反结论。

---

## 2. `重放` 不是 `CardKeyword`

`CardKeyword` 枚举只有：`None, Exhaust, Ethereal, Innate, Unplayable, Retain, Sly, Eternal`。

重放数由两个字段合成：

```text
CardModel.BaseReplayCount
+ CardModel.ExtraReplayThisTurn
→ EnchantmentModel.EnchantPlayCount(...)      // 附魔可以在这一步 +1
→ CardModel.GetEnchantedReplayCount()
```

所以附魔给"重放 1"要覆写 `EnchantPlayCount(int n) => n + 1`，参考 `Models.Enchantments/Spiral.cs`。
不要试图 `AddKeyword(Replay)`。

---

## 3. 附魔能不能加：基类已经帮你过滤好了

`EnchantmentModel.CanEnchant(CardModel)` 基类：

```csharp
CardType type = card.Type;
if ((uint)(type - 4) <= 2u) return false;      // Status(4) / Curse(5) / Quest(6)
if (!CanEnchantCardType(card.Type)) return false;
if (card.Pile?.Type == PileType.Deck && card.Keywords.Contains(CardKeyword.Unplayable)) return false;
if (card.Enchantment != null && (!IsStackable || card.Enchantment.GetType() != GetType())) return false;
return true;
```

- `CardType`：`None=0, Attack=1, Skill=2, Power=3, Status=4, Curse=5, Quest=6`。
- 所以"诅咒加不上"是**引擎级约束**，不需要自己写白名单。
- `CardCmd.Enchant` 在 `CanEnchant == false` 时**抛异常**，批量附魔前必须先判。

---

## 4. 复制：`CreateClone` 与 `CreateDupe` 语义相反

- `CardModel.CreateClone()`：深拷贝，**要求牌当前在战斗牌堆里**（不在战斗牌堆会抛
  `Cannot create a clone of a card that is not in a combat pile`）。`CreateClone` 会把 `ExhaustOnNextPlay` 清掉。
- `CardModel.CreateDupe(newOwner)`：clone + `IsDupe`，并且**主动 `RemoveKeyword(CardKeyword.Exhaust)`**。
  → 要"复制品继承词条"，**必须用 `CreateClone`，不能用 `CreateDupe`**。
- 未实测：`CreateClone` 是否完整带上"玩家后加的词条"（`CardCmd.ApplyKeyword` 加的）与 `Enchantment`。
  代码路径走 `CardScope.CloneCard`，**理论上带**。（寄生脐带的复制效果已在 2026-12-15 晚删除，R2 测试随之取消；以上克隆语义仅作引擎参考。）

---

## 5. `AfterDeath` 里不能直接打牌

`Hook.cs` 顶部注释明确写了：击杀/死亡/战斗结束序列本身不应 yield（因为"自动打牌杀掉最后一个敌人时仍在抽牌"这类情况会炸）。

推论：「超引力核心」不能在 `AfterDeath` 里直接 `CardCmd.AutoPlay`，必须入队到牌结算结束后的稳定时机。
另外 `AfterDeath` 的签名自带击杀来源，别自己猜：

```csharp
public virtual Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
    CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
```

---

## 6. "谁引起的抽牌"有原生答案

`PlayerChoiceContext` 里有 `Stack<AbstractModel> _modelStack`，暴露 `ModelStack` 与 `LastInvolvedModel`；
引擎在每次模型发起动作前 `PushModel`。

所以 `AfterCardDrawn(ctx, card, fromHandDraw)` 里判断"这次抽牌是不是由某张牌的效果引起"：

```text
ctx.LastInvolvedModel is CardModel   // 是牌 → 是"卡牌的抽牌效果"
fromHandDraw                          // 这是"回合开始的正常抽牌"，要排除
```

---

## 7. 原版就有"随机费用"（混乱）的完整先例

`Models.Enchantments/Slither.cs`：

```csharp
override Task AfterCardDrawn(ctx, card, fromHandDraw)
    card.EnergyCost.SetThisCombat(NextEnergyCost());
    NCard.FindOnTable(card)?.PlayRandomizeCostAnim();

int NextEnergyCost() => Card.Owner.RunState.Rng.CombatEnergyCosts.NextInt(4);
```

→ 「癫狂回响」的"本回合混乱"照抄即可，改成 `SetThisTurn` 而不是 `SetThisCombat`。
→ 随机数流用 `Rng.CombatEnergyCosts`，保证联机一致。

---

## 8. 跨战斗"永久"只能在遗物上存计数

原版没有跨战斗的 Power。`Girya` 的做法：

```text
[SavedProperty] int TimesLifted;                       // 存在遗物上
override Task AfterRoomEntered(AbstractRoom room)
    if (TimesLifted > 0 && room is CombatRoom)
        PowerCmd.Apply<StrengthPower>(..., TimesLifted, ...);
```

「诡异脐带」的"永久力量"必须照这个模式，不能指望 `StrengthPower` 跨战斗。

---

## 9. 地图可以在拾取时改，且是原版正规玩法

`GoldenCompass`（黄金罗盘，`RelicRarity.Ancient`）：

```text
override bool HasUponPickupEffect => true
override async Task AfterObtained()
    GoldenPathAct = Owner.RunState.CurrentActIndex;
    await RunManager.Instance.GenerateMap();
override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex) { ... }
override IReadOnlySet<RoomType> ModifyUnknownMapPointRoomTypes(...) { ... }
```

「疑团碎屑」只需要**就地改节点类型**（`MapPoint.PointType` 是 `{ get; set; }`），再
`RunManager.Instance.InvokeMapChanged(clearDrawings: true)` 刷新，不需要重生成地图。

---

## 10. 问号意图原版就有

`MegaCrit.Sts2.Core.MonsterMoves.Intents` 里：

| 类 | IntentType | 贴图 | hover tip |
|---|---|---|---|
| `UnknownIntent` | `Unknown` | `atlases/intent_atlas.sprites/intent_unknown.tres` | 默认 |
| `HiddenIntent` | `Hidden` | 无 | `HasIntentTip=false` |

「盲目之种」的"意图变问号"直接复用 `UnknownIntent`，不要自己画图标。

**注意 hover**：`NIntent.OnHovered()` 在 `_intent.HasIntentTip` 时会 `ShowHoverTips(_intent.GetHoverTip(...))`，
换意图的同时要屏蔽 hover，否则文字照样漏。

---

## 11. 其它速记

- **状态牌模板**：`Burn.cs` —— `base(-1, CardType.Status, CardRarity.Status, TargetType.None)` + `Unplayable` + `MaxUpgradeLevel = 0`。
- **"失去生命值"**（无视格挡）用 `ValueProp.Unblockable`（引擎注释：`Unblockable = HP loss like Poison`），不是 `LoseMaxHp`。
- **改费 API**：`EnergyCost.SetThisTurn / SetThisCombat / SetUntilPlayed / AddThisTurn ...`（`LocalCostModifier`）。
- **"实际打出费用"**：`CardPlay.Resources.EnergySpent`（`ResourceInfo` 结构，含 `StarsSpent`）。
- **加牌进牌堆/手牌**：`CardPileCmd.Add(card, PileType, CardPilePosition, clonedBy, skipVisuals)`。
- **加词条**：`CardCmd.ApplyKeyword(card, params CardKeyword[])`。
- **先古偷看/强制选项**：开发控制台 `ancient <ID> [choice]`；`AncientEventModel.DebugOption`。
- **act 3 池现状**：`Nonupeipe` / `Tanx` / `Vakuu`；`Nonupeipe` 就是"9 池抽 3"的同款结构，直接抄。
- **共享先古（`SharedAncient`）不进 act 1**：`RunManager.GenerateRooms` 里 `State.Acts.Skip(1)` 才分配子集。

---

## 12. 工作区层面的坑

- `pwsh` 里 `Get-ChildItem -Recurse` 读中文文档会显示乱码（编码问题），**读文件用 `read` 工具，不要用 shell 的 `cat` / `Get-Content` 判断内容**。
- 工作区路径含空格，所有命令加引号。
- `git` 可能不在 PATH：用 `<Git 安装目录>\cmd\git.exe`，或把它加进 `$env:PATH` 前缀。

---

## 13. ❗ PowerShell 批量改中文文件会写坏（2026-12-14 实际踩到）

用 `Get-Content -Raw` + `Set-Content -Encoding utf8` 做批量替换时，PowerShell 把 UTF-8 文件
按本地 ANSI（GBK）解码，写回就变成乱码，且**有损**（无法逆向还原，每处坏点变成一个 `?`）。
本次造成 9 个文件损坏，全部重写才修好。

正确做法：

```powershell
$s = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
$n = $s -replace '旧','新'
[System.IO.File]::WriteAllText($path, $n, (New-Object System.Text.UTF8Encoding($false)))
```

或者干脆**用编辑工具逐个改**，不要用 shell 做中文文本批量操作。
同理：`Get-Content` 读中文文件在控制台显示乱码不代表文件坏了，判断内容一律用 `read` 工具。

---

## 14. 目录改名会失败、但移动文件可以

DSH 文件沙箱下，**重命名/移动整个目录会被拒绝**（`Move-Item` → 访问被拒绝），
但 `New-Item` 建目录、`Move-Item` 移动单个**文件**是允许的。

换目录名的可行流程：

```text
1. 建新目录
2. 递归建好所有子目录
3. 逐个 Move-Item 文件到新目录
4. Remove-Item 旧目录（此时已空）
```

---

## 15. RitsuLib 模型 ID：**会拆驼峰**，不是去掉下划线那么简单

默认规则是 `<MOD>_<CATEGORY>_<TypeName>`，每一段都过 `NormalizePublicStem`
（驼峰拆词 + 全大写）。所以：

- ModId `DevouringVoid` → `DEVOURING_VOID`
- 类名 `DevouringVoid` → `DEVOURING_VOID`
- 类别：`EventModel` → `EVENT`；`EnchantmentModel` → `ENCHANTMENT`
- 先古事件默认 ID 因此是 **`DEVOURING_VOID_EVENT_DEVOURING_VOID`**（不是 `DEVOURINGVOID_EVENT_DEVOURINGVOID`）
- 附魔默认 ID = **`DEVOURING_VOID_ENCHANTMENT_DEVOUR`**

遗物 / 卡牌可以用 `ModelPublicEntryOptions.FromFullPublicEntry("...")` 指定完整短 ID
（本项目的 9 遗物 / 2 卡就是短 ID：`DEVOURING_TENTACLE`、`UMBILICAL_PARASITE` 等）。
先古之民 / 附魔的注册 API **没有** publicEntry 重载，只能吃默认前缀 ID。

**教训**：本地化键和 `ancient` 控制台参数都必须用**注册日志里打印出来的实际 id**，
不要用设计文档里的短名。注册时 RitsuLib 会打一行 `Registered ... (id=...)`，直接照抄。

---

## 16. 往原版表里加 key：本地化文件必须放 `res://<ModId>/localization/<lang>/`

LocManager 加载 `res://localization/<lang>/*.json`，然后对每个基础表名调用
`ModManager.GetModdedLocTables(language, file)`，后者只认
`res://{mod.manifest.id}/localization/{language}/{file}` 并 `MergeWith` 到基础表。

- 想**扩展** `ancients` / `relics` / `cards` / `enchantments`：放
  `项目根/DevouringVoid/localization/{zhs,eng}/<表名>.json`（pck 内即 `res://DevouringVoid/localization/...`）
- 如果放在项目根 `localization/<lang>/<表名>.json`，pck 里会变成 `res://localization/...`，
  **覆盖**原版同名表 → 原版那批 key 全部变空缺。
- 自己新建的表（如 RelicTrade 的 `trade_ui`）才放项目根 `localization/`。

---

## 17. 先古事件的三类本地化键

`ancients` 表里的键（`A` = 先古的实际 ID）：

```text
A.title
A.epithet
A.pages.INITIAL.description
A.pages.INITIAL.options.<RELIC_ID>.title / .description    （选项）
A.pages.DONE.description
A.talk.firstVisitEver.0-0.ancient    （第一行：先古说）
A.talk.firstVisitEver.0-0.next       （**Next 按钮文案，除最后一行外必须有**）
A.talk.ANY.0-0.ancient
A.talk.ANY.0-0.next
```

- `.ancient` = 先古说、`.char` = 角色说；`r` 后缀（`0-0r`）= 重复对话。
- RitsuLib 的 `ModAncientEventTemplate` 默认从 `ancients` 表构建 `AncientDialogueSet`：
  `firstVisitEver.*`、`ANY.*`、每个原版角色的 `{CHAR}.*`。
- **`next` 键缺失时界面会把原始 key 画出来**（本次第一轮就是这样），不影响流程但很难看。
- `EventOption.FromRelic` 的标题/描述：先取 `<选项key>.title/.description`，取不到才回退到遗物名/`eventDescription`。

---

## 18. Godot 导出踩坑

- `export_presets.cfg` / `project.godot` **带 UTF-8 BOM 时 Godot 认不出导出预设**
  （报 `Invalid export preset name: BasicExport`，并列出空清单）。用 UTF-8 **无 BOM** 重写即可。
- Godot 导出需要 `APPDATA` / `LOCALAPPDATA` 可写；若失败，可指到
  `tools\appdata\Roaming` / `tools\appdata\Local` 再跑（和 RelicTrade 构建脚本一致）。
- Godot 的 .NET 编辑器要找 9.0.9 SDK；设 `DOTNET_ROOT=tools\dotnet`、`DOTNET_ROLL_FORWARD=Major`
  可绕过（导出 pck 不依赖 C# 编译，警告可忽略）。
- 图片/tscn 改了以后必须重新导出 pck 才能生效（DLL 不需要重编）。
- 首次导出前，新 PNG 会被 Godot 自动 reimport（会生成 `.png.import`，要保留）。

---

## 19. 单人测试环境（TestPilot）补充

- 主菜单「单人模式」点不开时：**先看时间线有没有新的待解锁项**（会弹一个解锁提示挡住/消耗点击）。
  玩家点掉后即可正常点击；不是 Mod 加载失败。
- 第二次启动曾变成全屏：确认测试统一用 `singleplayer.ps1 -Action start/run`，它带
  `--windowed --resolution 1280x720` 并把 `settings.save` 的 `fullscreen` 改 false。
- 通过 bridge 读界面文本用 `call texts`（带节点 `path`），找按钮路径可用
  `call tree {"path":"RootSceneContainer/Run/RoomContainer/EventRoom/EventContainer/AncientEventLayout","depth":6}`；
  推进先古对话点击 `.../AncientEventLayout/DialogueHitbox`（`press` 一次即推进到下一行，最后一轮后该节点被移除）。
- **先古房间背景要过扫描才能铺满**：`NAncientBgContainer` 在 16:9 下会把整个容器 `scale=0.89`、`pos=(0,40)`，
  所以背景场景如果只是"铺满父容器"，四周会留下暗边。原版 `neow.tscn` 的做法是
  TextureRect 用 `layout_mode=0`、`offset_left=-330 / offset_top=-49 / offset_right=2252 / offset_bottom=1172`
  （比 1920×1080 大一圈），缩放后正好铺满屏幕。我们的 `devouring_void_background.tscn` 已改成同样的过扫描
  （`expand_mode=1` + `stretch_mode=6` 保持比例铺满）。**别只看到容器 0.89 缩放就下"原版也这样"的结论**，
  要对照原版场景的节点数据。
- **过扫描会裁画面**：照抄原版 offsets 后，16:9 下可见的只是 16:9 原图的中央约 83.5% 宽 × 76% 高
  （顶部还被 HUD 盖住一截），主体边缘会被切掉。最终方案改成：背景 TextureRect **正好放在可见区域**
  （设计坐标 `-118.65,-111.69` → `2038.65,1101.8`，16:9 比例），再用一层深色 `ColorRect` 垫底
  （`-600,-400` → `2800,1600`）。16:9 下显示整张 16:9 图（只被顶部 HUD 挡），非 16:9 比例露出的边缘由深色底补。
  这一方案和原版"永远铺满但裁掉四周"不同，是刻意取舍；以后若改分辨率/宽高比要重新测。
- 16:10（`-Resolution 1280x800`）通过 `singleplayer.ps1` 启动后截图仍是 1280×720，说明窗口尺寸参数
  被游戏自己的窗口设置覆盖；想测宽高比要先改测试档窗口尺寸。

---

## 20. 脚本执行策略

新流程直接调用 `src\TestPilot\tp.cmd`（内部是 `bin\tp.exe`），不需要点源旧 `.ps1`；旧 `_env.ps1` / `_bridge.ps1` / `scripts\*.ps1` 只是兼容包装，仍可能受执行策略限制。若必须运行旧 `.ps1`，用
`Set-ExecutionPolicy -ExecutionPolicy Bypass -Scope Process -Force`，
或用 `powershell -NoProfile -ExecutionPolicy Bypass -File ...`。

---

## 21. 阶段 1 实测确认的引擎细节

- **"战斗开始时加牌入手"用 `AfterSideTurnStart` + 首回合判定**（原版 `BigHat` 的写法），
  不要用 `BeforeCombatStart`：它在 `StartTurn` 抽初始手牌之前，语义/时序都不同。
  ```text
  AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
      if (!participants.Contains(Owner.Creature) || Owner.PlayerCombatState?.TurnNumber > 1) return;
      var card = combatState.CreateCard<T>(Owner);
      await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner);
  ```
- **`BeforeCombatStart` 挂 Power 没问题**：旧日胞衣在这里 `PowerCmd.Apply<IntangiblePower>(..., 1m, ...)`，
  实测新战斗开局 `无实体(1)` 生效。
- **先古卡模板**：`CardRarity.Ancient` 的卡会自动走先古卡布局（边框/标题横幅/文本底），
  不需要额外 `CardAssetProfile`；`ModCardTemplate.AssetProfile` 留空即可用 RitsuLib 内嵌占位卡图。
- **"本回合免费"** 用 `CardModel.SetToFreeThisTurn()`（= 能量与星费都设 0，回合末/打出后恢复），
  不要只改 EnergyCost。
- **生成随机卡**：`CardFactory.GetDistinctForCombat(Owner, 候选, 数量, Owner.RunState.Rng.CombatCardGeneration)`，
  候选来自 `Owner.Character.CardPool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)`；
  升级用 `CardCmd.Upgrade(card)`（**void**，不用 await）；加词条 `CardCmd.ApplyKeyword(card, ...)`；
  入牌堆 `CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner)`。
- **卡面本地化不要重复写关键词**：引擎会自动在描述前渲染关键词行
  （如 `[gold]保留[/gold]。`、`[gold]虚无[/gold]。`、`[gold]不能被打出[/gold]。`）。
  我们一开始在 `DEATH_RAY.description` 里写了「保留。」、`UMBILICAL_PARASITE.description` 里写了
  「不可打出。虚无。」，结果状态文本里出现两遍。**描述里只写效果，不写关键词名**。
- **遗物 `AfterObtained` 会被控制台 `relic add` 触发**，适合做效果测试；`fight <ENCOUNTER_ID>` 直接进战斗，
  `card <CARD_ID> hand` 生成指定卡，`energy N` 加能量，`win` 直接获胜，`play_card {"handIndex":i,"target":j}` 出牌。

- **TestPilot bridge 的 state 结构**：战斗数据在 `state.combat`（`hand` 每张有 `index/name/cost/id/text/playable`，
  `powers` 或 `players[0].powers`、`discardPile/exhaustPile` 是数量、`drawPileCards/discardPileCards` 是列表）。
  不在战斗时 `state.players[0].deck` 有每张牌 description（可确认附魔关键词）。

- **RitsuLib 的模型 ID 与本地化键已在阶段 0 确认**：先古 `DEVOURING_VOID_EVENT_DEVOURING_VOID`、
  附魔 `DEVOURING_VOID_ENCHANTMENT_DEVOUR`，遗物/卡牌用短 ID（`DEVOURING_TENTACLE`、`DEATH_RAY` 等）。

---

## 22. 美术接入与看卡面（2026-12-14 新素材实测）

- **卡面插画直接指向 `res://images/...png` 即可**：
  `public override CardAssetProfile AssetProfile => new(PortraitPath: "res://images/cards/death_ray.png");`
  RitsuLib 的 `CardPortraitPath` 补丁会把 `PortraitPath` 换成这个路径；素材没接之前是 RitsuLib 内嵌的黑白占位图。
- **竖版/横版**：普通/状态卡 512×389（横），先古卡（`CardRarity.Ancient`）512×720（竖）；
  死光用 `CardRarity.Ancient` 后自动走先古卡布局，竖版卡图显示正常。
- **看卡面的大图**：进牌组界面（局内 `GlobalUi/TopBar/RightAlignedStuff/Deck` → `NDeckViewScreen`），
  点 `CardGrid/ScrollContainer/SortingOptions/HBoxContainer/CostSorter` 切到**费用升序**，
  0 费的新卡会排到最前（死光、脐带寄生都是 0 费）。卡牌在牌组里时可用
  控制台 `card <ID> Deck` 临时塞一张看图（只在测试档用）。
- **附魔图标**：`NCard` 的 `%Enchantment/Icon` 取 `enchantment.Icon`；附魔后的卡在费用下方/卡图左上会显示图标。
- **历史头像 vs 地图节点图标**：
  - 事件对话框里的头像（`NAncientDialogueLine`）用的是 **`RunHistoryIcon`**（`ui/run_history/*.png`，88×88）——
    所以我们的事件截图里能看到历史头像；
  - 地图上的节点（`NAncientMapPoint`）用的是 **`MapIcon`**（`packed/map/ancients/*.png`，278×278），
    只有那一个 act 的先古抽到本 Mod 才会出现。Glory 原版候选是 `Nonupeipe`/`Tanx`/`Vakuu` 3 个，
    加上本 Mod 约 1/4（另可能还有共享先古）。**同一局里 `console act 3` 重跳不会重抽先古**（6 次都是同一个原版图标），
    要看得开新局；本轮没验证到地图节点图标。
- 日志里 `ERROR: Invalid Task ID ... worker_thread_pool.cpp:418` 是 Godot 线程池/测试桥启动时的既有噪声（每次启动都有），
  与 Mod 无关，不必当成本次改动的问题。

---

## 23. 2026-12-15 改动记录（看代码前先读）

- **"战斗开始、抽初始手牌之前把手牌塞进去"用 `BeforeHandDraw`**（原版冷光 = `Luminesce` 的遗物
  `RadiantPearl` / `BlessedAntler` 的写法），不是 `AfterSideTurnStart`：
  ```text
  BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
      if (player != Owner || Owner.PlayerCombatState?.TurnNumber != 1) return;
      var cards = [combatState.CreateCard<DeathRay>(Owner), combatState.CreateCard<DeathRay>(Owner)];
      await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner);
  ```
  这样加进去的牌排在初始抽到的 5 张牌**左边**（原来的 `AfterSideTurnStart` 是抽完才加，排在最右）。
  注意 Hook 每回合抽牌前都会调，必须用 `TurnNumber == 1` 限首回合。
- **可升级的动态张数**：`CanonicalVars => new[]{ new CardsVar("Cards", 2) }`；
  `OnUpgrade(){ base.DynamicVars.Cards.UpgradeValueBy(1m); }`；`OnPlay` 用 `base.DynamicVars.Cards.IntValue`；
  本地化描述用占位符 `{Cards:diff()}`（看原版 Offering：`抽{Cards:diff()}张牌。`）。
  死光 `MaxUpgradeLevel` 由 0 改 1，普通 2 张、升级 3 张。
- **死光加了 `Exhaust`**（保留 + 消耗）；打出处请不要再在描述里写「消耗」，引擎会自动渲染关键词行。
- **卡名/ID 改名（2026-12-15）**：卡牌 `UmbilicalParasite` → `ParasiticUmbilical`、
  短 ID `UMBILICAL_PARASITE` → `PARASITIC_UMBILICAL`、中文「脐带寄生」→「寄生脐带」、英文
  `Umbilical Parasite` → `Parasitic Umbilical`。**卡图文件名仍是 `images/cards/umbilical_parasite.png`**（未改名）。
  控制台测试命令随之改为 `card PARASITIC_UMBILICAL hand`。
- **诡异脐带 T11（部分，2026-12-15，未测）**：`BeforeCombatStart` 里
  `CardPileCmd.AddToCombatAndPreview<ParasiticUmbilical>(Owner.Creature, PileType.Draw, 1, Owner, CardPilePosition.Random)`
  （原版 `TeaOfDiscourtesy` 加 Dazed 的写法）。**牌组里没有这张牌**，是每场战斗新生成的；
  `[SavedProperty] int StrengthStacks` + 重挂力量还没做，等 T12（寄生脐带自身效果）一起。
- 这批改动 **只构建 + 重新导出 pck + 部署，没有启动游戏**（用户要求下次一起测）。

---

## 24. 遗物反馈机制（2026-12-15 调研，结论）

- **头顶悬浮透明图标 = `RelicModel.Flash()`**：→ `Flashed` 事件 → `Player.OnRelicFlashed` 播 `FlashSfx`
  并在 `target.GetVfxContainer()` 里加 `NRelicFlashVfx.Create(relic, target)`（遗物图标叠 3 层淡出约 1s）；
  `NRelicInventoryHolder` 也订阅 `Flashed` 在遗物栏上方播 `DoFlash()` 粒子。**效果真正生效的钩子里调 `Flash()`**。
  原版 `Fiddle`：`ShouldDraw` 返回 false → `CardPileCmd.DrawInternal` 走 `Hook.AfterPreventingDraw(combatState, modifier)`
  → 只调那个拦截者（遗物）的 `AfterPreventingDraw()` → 它在那里 `Flash()`。
- **遗物栏脉冲 = `RelicModel.Status = RelicStatus.Active`**：`NRelicInventoryHolder.RefreshStatus` → `RelicModel.UpdateTexture`
  → shader `_pulse=1`（Active）/ 0（Normal）；`Disabled` → `_isUsed=1` 且图标灰掉。语义是“下一次相关时机生效”（armed）。
  原版 `PaelsEye`：回合开始未用 → Active，打牌 → Normal，触发（额外回合）→ `Flash()`+Normal+已用，战后复位；
  `Vambrace`：开战 Active，翻倍触发时 `Flash()`+Normal，战后复位。
- **原版拾取类遗物不在 `AfterObtained` 里 `Flash()`**（用 `NCardEnchantVfx`/卡牌预览等专用表现）；
  目前我们的 `噬灭之触`/`旧日胞衣` 在 `AfterObtained` 里调了 `Flash()`，事件房间大概率只会播遗物栏粒子/音效。
- 本 Mod 里唯一明确需要 `Active` 脉冲的是 **癫狂回响**（每回合第一次卡牌效果抽牌，触发前 Active、触发后 Normal）；
  其余都是瞬时触发（只 Flash）或常驻被动（不 Flash）。完整落点表见 `architecture.md` §4.10。

---

## 25. 阶段 2（T11–T15）引擎细节（2026-12-15，代码写完、未进游戏）

- **`AfterCardDrawn` 的 "谁引起的抽牌" 不能用 `LastInvolvedModel`**：
  `Hook.AfterCardDrawn` 会对每个监听者先 `choiceContext.PushModel(model)` 再调它的钩子，
  所以在我们遗物的 `AfterCardDrawn` 里 `LastInvolvedModel` 是**遗物自己**。
  正确做法：看 `choiceContext.ModelStack` —— 栈顶是 Hook 刚 push 的 `this`，**往下一层**才是发起抽牌的模型；
  `BranchingPlayerChoiceContext` 不把 `Source` push 到自己的栈里，要单独看 `branching.Source is CardModel`。
  （设计稿里写的 `ctx.LastInvolvedModel is CardModel` 是错的。）
- **回合结束时在手中的卡**：`HasTurnEndInHandEffect => true` + `override Task OnTurnEndInHand(PlayerChoiceContext)`；
  执行时牌在 Play 堆、结束后按虚无消耗/进弃牌（原版 `Burn` 模板）。
- **失去最大生命**：`CreatureCmd.LoseMaxHp(choiceContext, creature, amount, cardSourceOrNull)`，
  会把上限钳到最低 1，当前 HP 超过新上限的部分按 Unblockable|Unpowered 伤害扣掉（`MaxHpLost` 还会记进历史）。
- **卡牌深拷贝**：`CreateClone()` → `ClonePreservingMutability()` → `CardModel.DeepCloneFields()`：
  拷 `GetKeywordsWithSources(Local)`、`_keywordsAddedFromOutside/_keywordsRemovedFromOutside`、`Enchantment`、`Affliction`；
  `CreateClone()` 只在战斗内可用（牌必须在战斗牌堆或 Pile==null）。（复制效果已删，R2 作废；仅作引擎参考。）
- **跨战斗"永久"数值**（壶铃模式）：`[SavedProperty] public int StrengthStacks` + `ShowCounter => true` +
  `DisplayAmount` + setter 里 `InvokeDisplayAmountChanged()`；每次 `BeforeCombatStart` 重新
  `PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, StrengthStacks, Owner.Creature, null)`（参照原版 `Girya`）。
- **加入抽牌堆**：遗物每战加卡用 `CardPileCmd.AddToCombatAndPreview<T>(Owner.Creature, PileType.Draw, 1, Owner, CardPilePosition.Random)`
  （原版 `TeaOfDiscourtesy`）；卡的效果加复制用 `CreateClone()` + `CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Draw, Owner, CardPilePosition.Random)`（引擎参考；本 mod 寄生脐带已不用）。
- **战后奖励阶段**：`BeforeCombatRewardOffered(RewardsSet rewards, CombatRoom room)`（每个玩家的 RewardsSet 各调一次）。
  `Owner.RunState.Rng.Niche` 选分支和选牌（用 run 级 RNG 保证联机一致；用 `Niche` 而非 `UpFront`/`CombatCardSelection`，避免扰动地图/遭遇生成和战斗内选择流）。
  休息用 `PlayerCmd.MimicRestSiteHeal(Owner, playSfx: false)`（走原生休息逻辑，枕头生效）；
  升级用 `Owner.Deck.Cards.Where(c => c.IsUpgradable)` + 优先 `CurrentUpgradeLevel == 0`，然后 `CardCmd.Upgrade(card)`（默认带升级 VFX）。
  `CardCmd.Upgrade` 只在 `CombatManager.IsEnding`（战斗中敌人全死、结算还没完）时直接 return；奖励阶段 IsInProgress=false，IsEnding=false，可正常升级。
- **改地图**：`Owner.RunState.Map.GetAllMapPoints()` 遍历 `MapPoint.PointType`（setter 公开），改完必须
  `RunManager.Instance.InvokeMapChanged(clearDrawings: true)` 刷新；`SerializableMapPoint` 会随存档保存。
  注意 `CanBeModified` 是地图生成阶段的标记，不限制运行时修改（保底休息处的 CanBeModified=false 也能改）。
- **遗物计数/显示**：`ShowCounter`/`DisplayAmount` 在 `RelicModel` 上可 override（`ModRelicTemplate` 没封）；
  `ModRelicTemplate.ExtraHoverTips` 是 sealed 的，额外提示要覆盖 `AdditionalHoverTips`，
  `HoverTipFactory.FromPower<StrengthPower>()` 可加力量提示。
- **表现定稿（用户 2026-12-15 确认）**：与游戏内一致，不做额外处理 ——
  拾取时（`AfterObtained`）不调 `Flash()`；噬灭之触不做 PaelsClaw 的 `NCardEnchantVfx`；
  异形构造体不加“手牌有≥3费就闪”的可选脉冲。我们已去掉噬灭之触/旧日胞衣 `AfterObtained` 里的 `Flash()`。

---

## 26. 寄生脐带改版（2026-12-15 下午）与「凋萎」WITHER 的假升级

- 改版口径：**去掉虚无**（`CanonicalKeywords` 只留 `Unplayable`）；**失去 2 点生命上限 → 失去 3 点生命值**；
  **触发一次效果后这张牌自己升级**（每级 +3 点生命损失、`+N` 显示；每场战斗由遗物新发的都是 0 级；**2026-12-16 起假升级上限 +2**，见 §34）。
- **失去生命值**写法同 Offering/死光：`HpLossVar(3m)`（描述占位 `{HpLoss:diff()}`）+
  `CreatureCmd.Damage(ctx, Owner.Creature, DynamicVars.HpLoss.BaseValue, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, null)`。
  `LoseMaxHp` 改上限那一版弃用（它还会把超过新上限的 CurrentHp 转伤害）。
- **状态牌"可多次升级"照原版「凋萎」`Wither`**（`Models.Cards/Wither.cs`；2026-12-16 起最多 +2）：
  - `MaxUpgradeLevel => 0`，所以 `CardCmd.Upgrade` 之类的普通升级不会动它；
  - 自己维护 `_upgradeLevel`，`FakeUpgrade()` 里 `升级等级++` + `DynamicVars.HpLoss.UpgradeValueBy(3m)`；
  - `override string Title`：等级 > 0 时 `$"{base.Title}+{等级}"`（Wither 是同款，标题显示 +1/+2…）；
  - Wither 还会按等级换 3 张立绘（wither1/2/3）；我们 2026-12-15 晚也加了升级图：0 级原图、+1 用 `umbilical_parasite_1.png`、+2 用 `umbilical_parasite_2.png`（2026-12-16 上限 +2）。
    实现不能 override `CardModel.PortraitPath`——RitsuLib 的 `CardPortraitPathPatch` 是前缀，会优先用 `CustomPortraitPath` 并跳过原 getter；
    所以 override 的是 `ModCardTemplate.CustomPortraitPath`（按 `UpgradeLevel` 返回路径）。`AllPortraitPaths` 也会读它（按当前等级预加载；升级后的图按需加载）。
  - 原版 `Aeonglass` 会在 `FakeUpgrade()` 后把新生成的 Wither 对齐到当前等级（`MatchWitherToUpgradeCount`）——我们不需要：
    每战由 `AddToCombatAndPreview<ParasiticUmbilical>` 从 canonical 新建 → 自然 0 级。
- **2026-12-15 晚删掉了复制效果**（不再 `CreateClone()` / 往抽牌堆加复制），所以之前记录的"克隆带假等级 / 复制品保留复制时等级 / R2 词条继承"全部不再适用于这张卡；R2 也随测试用例一起删了。
- 无虚无后：回合结束执行 `OnTurnEndInHand` 后按 `else if (Ethereal)` 判断为 false → 正常进弃牌堆；
  本场战斗内洗回可再抽到，于是能多次触发、多次升级。

---

## 27. 第一轮用例测试（r1，2026-12-15）经验

- **「单人模式」灰掉 = 测试档不是当前进度**：r1 根因是 `singleplayer.ps1` / `multiclient.ps1` 的 `Get-SteamSaves`
  只拷 `steam\<id>\profile1\saves`（普通档，2026-06-27、schema 21、57 epochs），而新版 Mod 进度在
  `steam\<id>\modded\profile1\saves`（schema 27、65 epochs、864 张卡）。旧档被新版本启动迁移，多出的
  `FOOL1..7_EPOCH` / `BLITZ_EPOCH` 里有一个变成 `Obtained` → `NMainMenu.UpdateTimelineButtonBehavior()` 在
  `GetDiscoveredEpochCount() > 0 && !HasRunSave` 时禁用 Singleplayer/Multiplayer/Compendium，要求先去时间线揭示
  `Obtained` 槽位。**已修**：两个脚本现在优先 `modded\profile1\saves`（找不到才退回普通 profile1）；
  `prepare` 的输出会打印 `source profile:`。当前 1004 已复制 Steam modded 进度（无待揭示）。
- **默认角色**：CharacterSelect 默认取存档 `preferred_standard_character`；r1 时旧档迁移成了「愚者 The Fool」
  （起始遗物「歌曲之弓」，开战给 `瞄准` 并自己 Flash）。复制 Steam modded 后是 Ironclad。
  做「本角色卡池」类验证时先确认当前角色/起始遗物；截图里的 Flash 可能是别的遗物（歌曲之弓的十字弓）。
- **死光生成到 X 费稀有攻击时「本回合可免费打出」对 X 费牌不生效**（r1 生成到 `重复射击 REPEAT_SHOT`）：
  `SetToFreeThisTurn()` → `SetThisTurnOrUntilPlayed(0)`，而 `CardEnergyCost.GetWithModifiers` 在 `CostsX` 时直接返回 base、
  `GetAmountToSpend()` 对 X 费返回当前能量。原版 `BulletTime` 会跳过 X 费牌（`if (!card.EnergyCost.CostsX)`），
  但 `InfernalBlade`（随机攻击 + `SetToFreeThisTurn()`）不跳过——与我们同款。**用户 2026-12-15 确认 X 费不受费用影响是正常的，不改**。
- r1 已实测的 C/D/E 结论与截图在 `src\TestPilot\out\DevouringVoid\2026-12-15-r1\README.md`；
  `C5 拾取不 Flash` 没法自动断言音效，只能按代码（已删 Flash）+ 截图（无头顶层）判断。

---

## 28. 两个「原版怎么做」的事实（2026-12-15 晚，已按此改）

### 28.1 先古选项/遗物描述的高亮

- `EventOption.FromRelic`: 选项标题/描述优先用 **event 的 option 专用 loc**
  （`...pages.INITIAL.options.<RELIC_ID>.title/.description`），没有才退回 `relic.Title` / `relic.DynamicEventDescription`。
  原版先古一般没有 option 专用 loc → 显示的就是遗物描述；我们两套都写了 → 两边都要同步改。
- 原版用的是 BBCode 富文本约定（`relics`/`cards` loc）：
  - 数字 `[blue]…[/blue]`（例：`失去[blue]9[/blue]点最大生命值`）；
  - 关键词、卡牌名、遗物名 `[gold]…[/gold]`（例：`“[gold]打击[/gold]”`、`[gold]无实体[/gold]`、`[gold]手牌[/gold]`）；
  - **附魔名 `[purple]…[/purple]`**（例：`为所有的“[gold]防御[/gold]”[gold]附魔[/gold]：[purple]特兹卡塔拉的余烬[/purple]`）。
  - 所以「噬灭」按附魔名处理 → `[purple]噬灭[/purple]`；`噬灭之触`/`死光`/`寄生脐带` 等卡牌名 `[gold]`。
- 2026-12-15 晚已补：9 条选项描述 + 9 条遗物描述（zh/en）都加上标记；`噬灭`→`[purple]噬灭[/purple]`、卡牌名/关键词 `[gold]`、数字 `[blue]`；未进游戏验证渲染。

### 28.2 随机把一张手牌变 0 费时，原版会优先真花钱的牌

- `MummifiedHand.AfterCardPlayed`（遗物「干瘪之手」）：
  1. `list` = 手牌中 `EnergyCost.GetWithModifiers(None) > 0 || BaseStarCost > 0` 的牌；
  2. 先从 `list` 里找 `CostsEnergyOrStars(includeGlobalModifiers: true)` 的牌（即**当前**真的要花能量/星的，X 费不算：`CostsX` 返回 false）；
  3. 没有就从整手 `cards` 里找 `CostsEnergyOrStars(true)`；
  4. 再没有就从 `list` 里随便挑；最后才从整手挑；
  5. 选中后 `SetToFreeThisTurn()`（能量 + 星费，本回合或打出前有效）。
- `TouchOfInsanity` 也是 `FromHand(... CostsEnergyOrStars ...)` 过滤；`Flatten` 只改自己费用。
  没有共享 helper，原版就是在各效果里自己写这套优先级。
- 我们 `AberrantConstruct.AfterCardPlayed` 目前是 `Rng.CombatCardSelection.NextItem(hand)` 直接从整手随机
  → 可能选到已经 0 费或 X 费的牌，效果浪费；应照 `MummifiedHand` 优先当前费用 > 0（且非 X）的牌。
  2026-12-15 晚已改：照 `MummifiedHand` 的优先级挑牌，但**只判能量、不管星费**，仍用 `EnergyCost.SetThisTurn(0)`；
  优先当前实际还要花能量且非 X 费的牌，再层层兜底。未进游戏验证。

### 28.3 死光生成候选里的 X 费稀有攻击（全解锁数据）

| 角色 | 稀有攻击数 | 其中 X 费 |
|---|---|---|
| 铁甲战士 IRONCLAD | 8 | 0 |
| 静默猎手 SILENT | 4 | 0 |
| 储君 REGENT | 9 | 1：天际钻头 HEAVENLY_DRILL |
| 亡灵契约师 NECROBINDER | 8 | 1：根除 ERADICATE |
| 故障机器人 DEFECT | 8 | 0 |
| 愚者 FOOL | 7 | 1：重复射击 REPEAT_SHOT |

- 生成 2 张时命中至少 1 张 X 费的概率：Regent 22.2%、Necrobinder 25.0%、Fool 28.6%；升级版 3 张：33.3% / 37.5% / 42.9%。
- 排除的代价只有这 3 张牌（另 3 个角色无影响）；X 费牌本身 3 能量时：根除 33、天际钻头 24、重复射击 39 伤害。

---

## 29. 阶段 3（T16–T18）实现笔记（2026-12-15 晚，未测）

### 29.1 Harmony 补丁接入

- `Entry.Initialize()` 在 `ModContentPackBuilder...Apply()` 之后 `new Harmony("DevouringVoid.patches").PatchAll(assembly)`；
  整段 try/catch，**目标缺失只记 Error 日志，不让 Mod 初始化失败**。
- 补丁都在 `DevouringVoidCode/Integration/BlindSeedPatches.cs`（盲目之种的三件事 + 额外补的敌人本体悬停过滤）。
- 修改带参数的方法参数用 **同名的 `ref` 参数**（`Prefix(Creature? dealer, ref ValueProp props)`、`Prefix(ref AbstractIntent intent, ...)`）；
  Harmony 会把改后的值传回原方法。改属性 getter 用 `[HarmonyPatch(typeof(Creature), "HoverTips", MethodType.Getter)]` +
  `Prefix(Creature __instance, ref IEnumerable<IHoverTip> __result)` 并 `return false`。
- 目标签名（v0.115.0，供日后核对）：
  - `CreatureCmd.Damage` 8 参核心重载：`(PlayerChoiceContext, IEnumerable<DamageTargetData>?, decimal, ValueProp, Creature?, CardModel?, CardPlay?, ModifyDamageHookType)`；
  - `NIntent.UpdateIntent(AbstractIntent, IEnumerable<Creature>, Creature)`（public）、`NIntent.OnHovered()`（private、无参）；
  - `Creature.HoverTips` getter。

### 29.2 盲目之种

- **攻击无视格挡**：条件按 `dealer?.Player?.Relics` 里有没有 `BlindSeed` + `props.Move && !props.Unpowered`，加 `ValueProp.Unblockable`。
  用 `dealer.Player` 而不是"本地玩家"：每个玩家的遗物只管自己的攻击，多人下各端判定一致。Osty 的攻击 dealer 不是玩家、不触发（保持建筑 §4.9 口径）。
- **免疫虚弱/脆弱/易伤 + Flash**：`TryModifyPowerAmountReceived` 里对 `target == Owner.Creature && canonicalPower is WeakPower or FrailPower or VulnerablePower && amount > 0` 归零（2026-12-16 扩展；实现是 `IsImmuneAffliction`）；
  `AfterModifyingPowerAmountReceived` 里 `Flash()`。引擎只会对"确实改了"的 modifier 调 `AfterModifying`（`receivedModifiers` 只收返回 true 的）。
  `amount <= 0` 时不拦截，避免影响"减少虚弱层数"之类的调用。
- **意图 → 问号**：`NIntent.UpdateIntent` prefix 在 `owner.IsEnemy && 本地玩家有 BlindSeed` 时把 `intent` 换成 `new UnknownIntent()`。
  `NIntent.OnHovered` prefix 在本地玩家持有时直接跳过；另外 `Creature.HoverTips` getter 也被过滤成只剩 Power 提示（否则悬停敌人本体还能看到意图）。
- 只影响本地玩家视角的这几处都是显示层；实际 `Monster.NextMove.Intents` 不改。

### 29.3 超引力核心

- `AfterDeath` 里只 `_pendingReplays.Enqueue(source.CreateDupe(Owner))` + `Flash()`；**复制必须在击杀当下创建**：
  `CreateClone()` 要求原牌在战斗堆里（此时 `source` 在 Play 堆）；等牌结算完再复制可能已经在非战斗堆。
  `CreateDupe` 会 `RemoveKeyword(Exhaust)` 并设置 `IsDupe`（结算后进 Limbo）。
- 稳定执行点选 `AfterCardPlayedLate`（`Hook.AfterCardPlayed` 的晚钩子，在所有 `AfterCardPlayed` 之后）；
  必须 `!cardPlay.IsLastInSeries` 则返回（带重放的牌全部结算完再重放），`_flushing` 防嵌套递归、外层 while 串行处理队列。
- 每场上限 20 次（`MaxReplaysPerCombat`），`BeforeCombatStart`/`AfterCombatEnd` 清空队列与计数。
- `CardCmd.AutoPlay(ctx, replay, null)`：`AnyEnemy` 由 AutoPlay 用 run RNG 从 `HittableEnemies` 随机选目标；`AllEnemies`/`RandomEnemy` 走牌自身逻辑。
- 进入队列的 `source` 是击杀时的攻击牌（dupe 或原牌）；不检查 `cardPlay`——`AfterDeath` 只有 source。

---

## 30. F 组测试（r2，2026-12-15 晚）经验

- **升级卡图实测通过**：`CustomPortraitPath` 按 `_upgradeLevel` 换图（0 原图 / +1 `_1` / +2 `_2`）在游戏里显示正常；
  （2026-12-15 当时测到 +1→+2→+3：6/9/12 点生命损失，+3 用 +2 花口图；**2026-12-16 起上限 +2**，以 §34 为准。）日志没有 `umbilical_parasite_1/2.png` 的 `Asset not cached` 警告（`AllPortraitPaths` 按当前等级给预加载，升级后的图按需加载无碍）。
- **遗物 inspect 缺 `flavor`**：点击遗物进入 `NInspectRelicScreen` 会显示 `CRAWLING_UMBILICAL.flavor` 原文（`godot.log` 有 RitsuLib Missing localization key 警告）。
  Mod 遗物目前 9 件都没写 `flavor`，需要给 `relics.json` 各补一条 `*.flavor`（中英）。
- **控制台 `fight` 与存档点**：console `fight` 跳进战斗不是正常房间流程；战斗里 Save & Quit → Continue 会回到上一个存档点（该次是第 2 层奖励界面），
  不是控制台跳进去的那场。F18 只验证了 `StrengthStacks`（读档后计数仍 3）；要完整 mid-combat 读档回归得用正常走地图进的战斗。
- **截取悬停放大的手牌/遗物**：桥接没有 hover 命令；用 PowerShell + Win32（`SetForegroundWindow` + `SetCursorPos` + `mouse_event`）
  把游戏窗口置前后移到卡牌/遗物图标上可以触发真实悬停（先 `ShowWindow(9)` + `SetForegroundWindow` 成功才有效）；bridge 的 `press` 遗物会直接开 inspect 界面。
- 其余 F 结论与证据在 `src\TestPilot\out\DevouringVoid\2026-12-15-f\README.md`；每场战斗前用 `console block 30` 隔离敌人攻击对 HP 的干扰。

---

## 31. G 组测试、原版凋萎颜色对照与 flavor 占位（2026-12-15 晚，r2 续）

- **G 组（Maddening Echo）**：用 `console relic add MADDENING_ECHO` + `console fight NIBBITS_WEAK` 测；
  G2–G7/G10–G13 通过（`out\DevouringVoid\2026-12-15-g\README.md`）。要点：`AfterCardDrawn` 在“首次卡牌来源抽牌”时 `CardPileCmd.Draw(2)`，
  额外两张用 `EnergyCost.SetThisTurn(Rng.CombatEnergyCosts.NextInt(4))`；原抽牌费用不变；`Shrug It Off`（抽1）→ 手牌 +3，`Offering`（抽3）→ 手牌 +5 而不是 +7；
  `GAME_PIECE`（棋子，遗物）+ `INFLAME`（能力）抽 1 不触发，也不消耗“本回合首次”；手牌满 10 时额外抽被上限挡住且不报错。
- **`godmode` 副作用**：`console godmode` 会给玩家 力量/缓冲/再生 999999999（HP 也满）；攻击牌伤害天文数字、一击必杀。
  G 测试里避免打攻击牌；不小心用「打击」杀了小啃兽 → 战斗结束，可拿这次结束验证 G13（下一战重新触发）。
- **原版 `Wither`（凋萎）颜色对照**：`out\DevouringVoid\2026-12-15-wither-check\wither_in_hand.png`。
  `console fight AEONGLASS_BOSS` → godmode → 等 `INCREASING_INTENSITY` 生成/升级 `凋萎+1` → 抽入手牌：
  state 文本 `[green]6[/green]`，截图数字也是**绿色**。原因：`Wither.FakeUpgrade()` 调 `Damage.UpgradeValueBy(3m)`（设 `WasJustUpgraded=true`）
  且从不 `FinalizeUpgrade()`；`diff()`=`ToHighlightedString(inverse:false)` 在 `WasJustUpgraded` 时强制比较值 1 → 绿色。
  所以寄生脐带的绿字**与原版一致**；`inverseDiff` 只在 `WasJustUpgraded=false` 时才按方向着色（如 FRIENDSHIP/PITY/PRECISE_CUT）。
  （用户后续确认记错；F27 项已删，保持不改色。）
- **relic status 不可观测**：bridge `state` 只给遗物名，`NRelic` 场景无 active 标志；`RelicModel.Status` 只影响材质 `_pulse` 参数。
  截 3 帧(0.5s 间隔)差分=0，Active 脉冲未能验出（G1 标 👤）；G8 行为上同回合不触发（G6）、下回合恢复（G7），`Status` 归代码。
- **遗物 flavor**：`NInspectRelicScreen` 用 `relicModel.Flavor.GetFormattedText()`；缺 `*.flavor` 时显示原始 key（RitsuLib 会 warn）。
  已在 `zhs/eng relics.json` 给 9 件遗物各加 `"*.flavor": ""` 占位；空串时 UI 无文字不报错，等用户文案再替换。
- **本轮构建插曲**：`dotnet build` 的 CopyMod 步骤报 `MSB3021 Access to the path ...\Mods\DevouringVoid\DevouringVoid.dll is denied`（尽管没有游戏进程、文件可被 PowerShell 读写）。
  绕过：`dotnet build ... -p:CopyModOnBuild=false -p:RunPckExport=false`（只编 DLL）后，用 Godot `--headless --path <proj> --export-pack BasicExport <temp pck>` 导出，
  再用 PowerShell `Copy-Item` 复制 DLL/PCK 到游戏 Mods（本次 PCK 20:55:54 已复制）。改本地化/PNG 后必须重新导出 pck，只复制 DLL 不够。

---

## 32. 遗物 outline 黑边、H 组测试（疑团碎屑）与 act 3 先古（2026-12-15 晚，r2 续）

- **遗物白色衬底的根因**：`RelicAssetProfile.IconOutlinePath` 指向的 `images/relics/*_outline.png` 是纯白剪影（RGB 255、alpha 剪影），游戏的 `NRelic` 小图标（遗物栏）与 `NEventOptionButton` 会把 `RelicModel.IconOutline` 作为轮廓层画出来；
  原版 `relic_outline_atlas` 是深色/黑剪影，所以原版是黑边。把 9 张 `_outline.png` 的 RGB 全改 0、保留 alpha（形状不变）后，遗物栏与原版一样为黑边；
  主图自带的 `#5A5C62` 深灰描边仍保留。白版备份在 `docs/art/backups/20261215_outline_white/`。这次用 PIL 改 RGB→0 后 `godot --headless --path <proj> --import` + `--export-pack` 重导 pck（21:06:42）。
  （`ancient_node_devouring_void_outline.png`、历史头像 `_outline` 是别的用途，本次未改。）
- **2026-12-15 后续（去内置灰描边）**：用户要求去掉 9 张遗物主图内置的 `#5A5C62` 深灰描边（它与 `_outline.png` 黑轮廓叠加）。已从原图（`docs/art/backups/20261215_relics_remaining/sources/`、`docs/art/backups/20261215_relic_devouring_tentacle/candidates/sources/`）按原选用版本重新去白底、缩放到 256×256，生成**无内置描边**主图；`_outline.png` 改为基于新主图 alpha 外扩 6px 的纯黑轮廓。旧主图/轮廓备份在 `docs/art/backups/20261215_relics_before_outline_removal/`。**改完 PNG 后需重新导入并导出 pck 才进游戏**（本步由后续构建处理）。
- **act 3 先古由地图种子决定**：`console act 3` 进 act 3 后，先古是 4 选 1（Nonupeipe/Tanx/Vakuu/DevouringVoid）。要测我们的先古需要**重开新局 reroll**（本次第 1 局 Vakuu、2/3 局 Tanx、第 4 局 DevouringVoid）或临时写死。
  别在同一局反复 `console act GLORY`/`act 1`+`act 3`：会报 `Cannot access a disposed object ... NBossMapPoint` 并把地图卡在 NMapRoom（可 Save & Quit→Continue 回到旧检查点）。
  地图 `NAncientMapPoint` 的私有字段 `_ancient` 可用桥接 `node members=["_ancient"]` 读出（如 `EVENT.DEVOURING_VOID_EVENT_DEVOURING_VOID`）。
- **H 组（疑团碎屑）实测摘要**（`out\DevouringVoid\2026-12-15-h\README.md`）：
  - 进 act 3 → 地图先古节点进入噬灭虚空事件 → 选项含「疑团碎屑」→ 选它 → 地图所有休息处变 ?；`console travel` 调试旅行后点击 ? 节点能进未知事件（打造时间），不崩。
  - 每场战斗后 `BeforeCombatRewardOffered` 随机休息或升级：用 `console damage <n> 0` 把血压到 30/80 再 `console win`：
    休息 → 60/80（燃烧之血 +6 + 休息 +24 = 30%×80；屏幕有绿色 +24 与星光）；升级 → 36/80（只 +6）且牌组随机一张未升级牌变 +（有升级卡牌与星光）；5 场结果为 休息/休息/升级/休息/升级。
  - 升级边界：用 `console remove_card <ID> Deck` 精简牌组、`console card DINGY_DAGGER Deck` 加黯淡匕首（MaxUpgradeLevel 很大）：
    黯淡匕首 +1 后（无未升级牌）下一次升级分支升到 +2（H10）；移除黯淡匕首后牌组无任何可升级牌，连续 3 场都回退休息（H11）。
  - H8 皇家枕头已测：`REGAL_PILLOW` 后同样 30/80 压血，结算 75/80（休息 24+15 再 +6）。H9 头顶 Flash 未截图确认（代码 `Flash()`）；H12/H13/H15 代码判定；H5 多人 ⏸。
- **存档/读档**：在 act 3 地图 Save & Quit → Continue 会回到上一个房间检查点（本次是未知事件「打造时间」开头），不是地图；但 `MapPoint.PointType` 的转换（休息→?）已存档，完成事件回地图后仍是 ?（H4 通过）。
- **RitsuLib 调试命令**（`ritsulib debug card ...`）默认被设置禁用（“RitsuLib 开发者工具已在设置中禁用”）；本次用原版控制台 `remove_card`/`card`/`damage` 完成 H10/H11。
- **地图滚动/点击**：用 Win32 `mouse_event` 滚轮（`0x0800`，正=上/负=下）可以滚动 `NMapScreen`；`console travel` 调试旅行下直接点击地图上可见的 ? 图标（OS 鼠标左键）可进入未知房间。

---

## 33. I/J 组测试（超引力核心、盲目之种）、新背景与开局方式（2026-12-15 晚）

- **新开局/reroll 不用重启游戏**：用户说明——退出到主菜单 → 放弃当前游戏 → 再开始新游戏即可（不必杀进程/重启）。act 3 先古是 3→4 池 25% 随机，reroll 用此法。
- **命令 id 踩坑**：
  - `console power` 用 `STRENGTH_POWER` / `WEAK_POWER`（不是 `STRENGTH`/`WEAK`）；目标索引 0=玩家、1=敌人0…
  - 噬灭附魔 id：`DEVOURING_VOID_ENCHANTMENT_DEVOUR`（不是 `DEVOUR`）；`console enchant <id> <amount> <handIndex>`。
  - `console damage <n> <creatureIndex>`（非卡牌来源、Unpowered、source=null）；`console block <n> <idx>`；对敌人压血用它。
  - 墨宝 `INKLETS_NORMAL` 有「滑溜」：第一次受伤只会掉 1 点（console damage 也会被吃），做击杀测试改用 `SLIMES_WEAK`（3 只，无减伤）。
- **I 组（超引力核心）实测**（`out\DevouringVoid\2026-12-15-ij\README.md`）：
  I1 击杀后重放（史莱姆 12→6）；I2 3 只各 5 血，一张打击全杀（连锁 2）；I3 非攻击击杀不触发；I4 最后一只击杀无重放不崩；
  I5 击杀瞬间超引力核心图标 Flash（04/05 可见，06 消失）；I7 死光生成「痛殴++」击杀 → 重放痛殴打中另一只 −12；
  I9 普通打击原牌进弃牌、重放复制牌不出现在手/弃/消耗；噬灭打击原牌按自身关键词消耗；
  I10 噬灭打击：敌人1 47→35（噬灭重放 6 + 超引力重放 6，原牌消耗）；顺序由 `IsLastInSeries` 判定；I8 的 20 次上限未达（战斗最多 3 敌人）→ 🧠。
- **J 组（盲目之种）实测**：意图全部显示 ?（state 底层 intents 仍真实）；悬停意图无提示、悬停敌人本体只显示力量等 Power 提示；
  敌人实际攻击/加力量不变；玩家攻击无视格挡（26 格挡仍然 6 伤害且格挡不减）；力量 +3 后伤害 6→9 仍穿透；玩家被施加虚弱不生效、敌人仍可被虚弱；
  被施加虚弱时玩家头顶出现盲目之种图标 Flash；敌人 16 攻击被 20 格挡正常挡住。J8 多人 ⏸。
  观察：J2 hover 意图后「?」图标数量看起来比未 hover 多（12 vs 13），没有真实意图/数值泄露；若在意观感可实机再看。
- **房间背景更新**：`images/bg_devouring_void.png` 换成「新 1」暖粉橙光版（2048×1152；旧版备份 `20261215_bg_replace`）；只改 PNG 也要重新 `--import` + `--export-pack` 才能进 pck；
  本轮 22:01:49 导入、22:01:53 导出并部署，在 `console ancient DEVOURING_VOID_EVENT_DEVOURING_VOID` 事件里确认新背景（`22_new_background_event.png`）。
- **别在奖励/地图界面强制开事件**：在 NRewardsScreen / NMapScreen 上调 `console ancient ...` 会出现 MapScreen+Rewards 叠加、事件不显示（19–21 中间态）；干净的新局房间（如 Neow 房间）调用正常。

---

## 34. 2026-12-16 平衡改动与补测（死光技能化、噬灭触过滤、盲目之种三免疫、脐带 +2、小邮箱联动）

- **死光改技能牌**：`DeathRay` 构造 `CardType.Attack → CardType.Skill`；描述/生成稀有攻击牌/保留/消耗/升级 2→3 张均不变。卡牌查看界面类型牌匾实测为「技能」，打出仍失去 5 HP、生成 2 张升级稀有攻击、自身消耗；测试报告 `out\DevouringVoid\2026-12-16-balance`（`08_deathray_skill_inspect.png`、`11_deathray_skill_play_sanity.json`）。
- **噬灭之触只附魔攻击/技能**：`DevouringTentacle.AfterObtained` 增加 `(card.Type == Attack || card.Type == Skill)`，能力牌不再附魔（`INFLAME` 无附魔；`SHRUG_IT_OFF` 有）；状态/诅咒/任务牌本来就由 `CanEnchant` 排除。注意 `state` 的 deck 卡片没有暴露 `type` 字段，验证靠 `text` 里是否含重放/消耗，或用卡牌查看界面看类型。证据 `01_tentacle_filter_state.json`。
- **盲目之种三免疫**：`BlindSeed` 的 `TryModifyPowerAmountReceived` / `AfterModifyingPowerAmountReceived` 从只认 `WeakPower` 扩展到 `WeakPower / FrailPower / VulnerablePower`（`IsImmuneAffliction`）；对玩家施加三种都归零、玩家 powers 为空；对敌人仍正常挂上；每次被归零触发 Flash。证据 `03_blindseed_player_immunity_flash.png`、`04_blindseed_immunity_state.json`。
- **寄生脐带升级上限 +2**：`ParasiticUmbilical` 加 `MaxFakeUpgradeLevel = 2`；`FakeUpgrade()` 到 +2 后直接返回。到 +2 后再触发**仍执行扣 9 生命 + 永驻 1 力量**，只是不再升级/标题保持 +2；生命损失最高 9；卡面用 +2 图。卡面文本加「（最多 +2）」/ "(max +2)"（实测 4 行能放下）。旧 F 组 r2 的「无上限/+3」记录已过时，以新测试与当前文档为准。证据 `09_umbilical_*`、`10_umbilical_plus2_hover_textfit.png`。
- **疑团碎屑 + 小邮箱（战斗结束触发休息）**：`MysteryDebris.BeforeCombatRewardOffered` 调 `PlayerCmd.MimicRestSiteHeal` → `HealRestSiteOption.ExecuteRestSiteHeal` → `Hook.ModifyRestSiteHealRewards`（小邮箱 `TryModifyRestSiteHealRewards` 加 2 个 `PotionReward`）→ `RewardsCmd.OfferCustom`（新建 RewardsSet）。因此在 `BeforeCombatRewardOffered` 内会**先弹出一个小邮箱的独立奖励界面**（标题「搜刮！」；只剩两瓶随机药水和「跳过」），本次按「跳过」后进入正常的战斗战利品界面；药水**不会并入同一个战利品列表**。药水按钮存在，但本次没有单独点取验证。若以后要合并进主战利品列表，需要改 MysteryDebris 的补偿/小邮箱联动实现；当前行为先记录。证据 `06_mystery_tinymailbox_attempt1.png`（虚弱药水+攻击药水+跳过）、`07_mystery_tinymailbox_after_potion_screen.png`（之后 11 金币/爆炸安瓿/卡牌）。
- **测试新开局**：主菜单→放弃当前游戏（确认弹窗 Yes）→常规新建，不需要重启进程；本次测试中途用过。
- **Godot 导出环境的坑**：`Godot_v4.5.1-stable_mono` 需要 .NET 8/9；直接运行报 "You must install or update .NET" 并崩溃（`-1073741819`）。构建/导出改用工作区 `tools\env.ps1`（设置 `DOTNET_ROOT=…\tools\dotnet`、`DOTNET_ROLL_FORWARD=Major`、PATH）再 `--headless --import` / `--export-pack`。`dotnet build` 的 CopyModOnBuild 仍按旧办法：`-p:CopyModOnBuild=false -p:RunPckExport=false` 只编 DLL，再用 Godot 导 pck，最后 `Copy-Item -Force` 覆盖到游戏 mods。TestPilot 2026-12-18 重构后新入口为 `src\TestPilot\tp.cmd`，新会话先读 `docs\SKILL.md`；不要再用 TestPilot 的 `_env.ps1` 做构建/导出。
- **文档口径**：死光=技能牌；噬灭之触只附魔攻击/技能；盲目之种免疫虚弱/脆弱/易伤；寄生脐带 +2 上限。`docs/gameplay/current-design.md`、`architecture.md`、`test-plan.md`、`handoff.md`、根 README、本地化均已同步；宣传图/封面预览（`docs/art/promo`，未导入）里的旧文案与死光类型牌匾尚未重出。

---

## 35. 2026-12-16 第二批平衡改动与强制先古开关（已实机）

- **旧日胞衣**：`ElderAfterbirth.AfterObtained` 的 `CreatureCmd.LoseMaxHp` 9 → **15**；`BeforeCombatStart` 在无实体后追加 `PowerCmd.Apply<RegenPower>(..., 4m, Owner.Creature, null)`。再生（`RegenPower`）是原版能力：回合结束回血、减 1 层、Buff/Counter；中文名「再生」。
- **异形构造体**：持续时间从本回合改本场战斗，使用 `target.EnergyCost.SetThisCombat(0)`（只改能量费用；不要用 `CardModel.SetToFreeThisCombat()`，那会把星费也归零，超出这次要求的范围）。选牌优先级/实际费用判定不变。
- **超引力核心（击破格挡触发）**：
  - **不要用 `AfterBlockBroken`**：它的参数只有 `(choiceContext, target, breaker)`，只有 breaker 生物，拿不到「哪张攻击牌」；无法复制触发牌。
  - 用 `AfterDamageGiven(PlayerChoiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)`：`result.WasBlockBroken` + `cardSource` 才能确认「你的攻击牌」并 `CreateDupe`。
  - `AfterDamageGiven` 在 `CreatureCmd.Damage` 结果循环里、`Kill` 之前调用。**按用户最终口径：满足条件即触发，不去重**（初版按 (source,target) 去重的 `_blockBreakTriggered` 已删除）。所以同一次攻击同时破盾并击杀时，`AfterDamageGiven` 与 `AfterDeath` 都会入队（共 2 次重放）；多段攻击先破盾后击杀、全体攻击对每个目标/事件也分别触发。重放是新的复制牌，若再满足条件会继续连锁；仍受本场 20 次上限。
  - `TryEnqueueReplay` 抽出公共入队逻辑（owner/type、`HittableEnemies`、20 次上限、`CreateDupe`、`Flash`）；原 `AfterDeath` 击杀路径保持不变。
  - 只认 `cardSource.Type == Attack` 且 `target.IsEnemy`；敌人攻击/技能/毒/遗物等不触发（I13 仅代码过滤，未单测）。
- **第二批实测**：DLL 45,056 / PCK 4,055,016（18:53），测试 `out\DevouringVoid\2026-12-16-batch2`。C1/C2（80→65；开战无实体1+再生4）、D1/D3（0 费持续到下一回合）、I11（单体破盾）、I12（同击破盾+击杀触发 2 次）、I14（AOE 破盾→重放击杀→再重放）通过；I13 未单测。测试后游戏已停止。
- **强制 Act3 噬灭虚空开关（已实现并实测；1.0.1+ 发布构建包含）**
  - RitsuLib 0.6.18 有玩家可见的模组设置页：在 `Entry.Initialize` 调 `RitsuLibFramework.RegisterModSettings(ModId, page => ...)`；实际用 `page.WithTitle(...).AddSection("testing", s => s.AddToggle("force_act3_ancient", label, binding, description))`。值用 `ModSettingsBindings.Callback<bool>(ModId, "force_act3_ancient", getter, setter, Save, SaveScope.Global)` 绑定到 `DevouringVoidSettings.ForceAct3Ancient`；持久化到 `user://DevouringVoid/settings.txt`（`OS.GetUserDataDir()`，测试环境为 `%APPDATA%\SlayTheSpire2\DevouringVoid\settings.txt`）。
  - 强制点：`ActModel.GenerateRooms(Rng, UnlockState, bool, bool)` 末尾会 roll `_rooms.Ancient`；用 Harmony postfix，当 `__instance.Index == 2` 且开关 true 时写 `__instance.GetRoomsDebug().Ancient = ModelDb.AncientEvent<DevouringVoid>()`（`RoomSet.Ancient` 有公开 setter，`GetRoomsDebug()` 返回该 `RoomSet`）。`ForceAncientSettingPatch` 放在 `Integration/`。
  - 时机：`RunManager.GenerateRooms` 在开新局时一次性为**所有幕**生成房间/先古；所以开关只在**开新局前**打开时生效，已有 run 不追溯；要当前 run 生效需在进 Act3 时重 roll，改动更大。act3 先古池为 4 个（含本模组）各 25%。
  - **联机已改为主机权威（2026-12-16 晚，参考 RelicTrade）**：`LobbyBeginRunMessage` 只同步 players/seed/modifiers/act1，不含本开关；各端都会在本地 `GenerateRooms`。因此不能靠各端读本地文件。现在在 `StartRunLobby.BeginRunForAllPlayers`（主机）前缀里用 RitsuLib `RitsuLibSidecarSyncMessages` 广播 `force_act3_ancient`（JSON，`ShouldBuffer=false`、`Reliable`、`Required`、`BroadcastScope=AllConnectedPeers`、`DispatchLocalOnBroadcast=false`、`ShouldBroadcast=false`）；客户端 `InitializeFromMessage` 清旧值，收到广播后缓存，`GenerateRooms` postfix 在客户端只读 `hostSynced`。`DevouringVoidSettings` 启动时 eager load 本地文件（避免各方本地缓存不一致的测试问题）；主机广播失败时也放弃强制，避免单边。RelicTrade 的 `TestCheats` 是同一思路（host-only + Sidecar broadcast），见其 `Testing/TestCheats.cs:28/90/161`。
  - 实测（`out\DevouringVoid\2026-12-16-host-sync`，2 人 host 1001/client 1002）：host on/client local off → 主机 & 客户端都 `force=True`，客户端日志 `local=False force=True` 且先收到 `host sync received enabled=True`，再收到 `LobbyBeginRunMessage`，两者 ancient 均 `DEVOURING_VOID_EVENT_DEVOURING_VOID`；host off/client local on → 客户端 `local=True force=False`、主机 `force=False`，两者都不强制。单机 log 仍 `local=True force=True`。测试后开关恢复 false、游戏停止。注意测试时两个副本共享一个 `user://DevouringVoid/settings.txt`，用“先起主机缓存 true、再改文件起客户端”制造不同本地值；只覆盖开局时已连接玩家，未做 late-join 重发。

---

## 36. 第二阶段设计调研（2026-12-18；Act1/Act2 已实现，见 §37–38）

- **惊逃 / `Stampede` 的时点**：`StampedePower.AfterAutoPostPlayPhaseEntered` 在玩家点击结束回合后调用；`CombatManager` 等所有玩家的 AutoPostPlay 钩子完成后才进入回合末，因此它**早于**虚无消耗与手牌 flush（见 `PlayerTurnPhase` 注释）。诅咒雕像要“点击结束回合后随机打一张消耗堆虚无牌”，应复用这个钩子，而不是 `AfterSideTurnEnd`。这也意味着当回合还在手里的虚无牌尚未进消耗堆，不会同回合被自动打出。
- **消耗堆自动出牌**：`CardCmd.AutoPlay(choiceContext, card, null)` 能直接处理已在消耗堆中的牌；`Eidolon.OnPlay` 就是从 `ExhaustPile.Cards` 批量 AutoPlay 的直接先例。不要额外先移动牌；按原版结果进弃牌/消耗。
- **`AfterDamageGiven` 的数据**：`DamageResult` 有 `BlockedDamage` / `UnblockedDamage` / `TotalDamage` / `WasBlockBroken`；`AfterDamageGiven` 每段伤害调用一次。吞噬烙印按 `BlockedDamage` 获得等量格挡（不是总伤害，也不是实际掉血），并在 `UnblockedDamage > 0` 时给 1 层再生；同一段命中格挡与生命时两项都触发。
- **荆棘时序**：`ThornsPower.BeforeDamageReceived` 在伤害前触发，`AfterDamageGiven` 在伤害后；所以单段攻击获得的格挡挡不住同段荆棘，多段攻击的后续伤害才可能被前段格挡挡住。用户已确认接受此口径。
- **任务牌转化**：`Dowsing`（寻龙尺）→ `Abundance`（富足）用 `CardType.Quest` + `CardCmd.TransformTo<T>`；牌组中的牌会参与 `RunState.IterateHookListeners(null)`，所以可在卡牌模型的 `AfterActEntered` 里检查 Act2 并转化。本模组的未知烙印拟用同样模式，转成升级版吞噬烙印。
- **隐藏随机**：`SlipperyBridge` 是“选项生成时预选非基础牌并显示”，`TabletOfTruth` 是 `base.Rng.NextItem` 随机升级且不展示具体牌；本模组倾听采用后者式的隐藏随机、但候选是所有 `IsRemovable` 牌（含基础牌）。
- **手牌费用随机**：`ConfusedPower` / `Slither` 用 `RunState.Rng.CombatEnergyCosts.NextInt(4)`，`SetThisTurnOrUntilPlayed` / `SetThisCombat` 二选一；幻象按 2026-12-18 图片版是“被抽到时一次性随机已有手牌、本回合直到打出”，**不是**持续光环。
- **永久改基础费用**：`CardEnergyCost.SetCustomBaseCost` 是公开但注释为“谨慎使用”的 API；`Canonical` 是印刷费用，不代表升级后的当前基础费用。实现阅读手稿时应读取当前基础费用再减 1，并做存读档验证。

---

## 37. 第二阶段 Act1「癫狂教徒」实现与测试（2026-12-18）

- **测试入口已切到 `tp`**：先读 `src\TestPilot\docs\SKILL.md`；本次用 `tp state 1004`、`tp mods --client 1004 --enable DevouringVoid --disable SpireAdvisor`、`tp run --client 1004`、`tp call ...`、`tp shot 1004 --maxwidth 1280`。`tp call` 的中文参数要写 UTF-8（无 BOM）JSON 文件并用 `@file.json` 传，PowerShell 用 ASCII 写 JSON 会把中文变成 `????`。
- **控制台进普通事件**：`tp call console '{"command":"event DEVOURING_VOID_EVENT_MAD_CULTIST"}'` 后，若从地图调用，地图界面可能仍盖在事件上；先 `tp call cancel {}` 关闭地图；本次第二次进事件时 `cancel` 没关，改按 `RootSceneContainer/Run/GlobalUi/MapScreen/Back` 才回到事件页。事件本身已进入（`room=EventRoom`），不要误判为事件失败。
- **事件注册/ID**：`ActEvent<Overgrowth, MadCultist>()` 实测 ID 为 `DEVOURING_VOID_EVENT_MAD_CULTIST`；本地化在 `localization/{zhs,eng}/events.json`。**最终流程**：初始页仅 `LISTEN`+`SEIZE` 二选一；`LISTEN` 页仅 `LISTEN`+`LEAVE`（不再出现夺印）；点击 `LEAVE` 直接 `SetEventFinished` 显示“你猛然惊醒，意识到不能再听下去了。”；`SEIZED` 也直接 `SetEventFinished` 显示叙事，**不再额外加离开选项**，两者都只剩「继续」回地图。无 `IsRemovable` 时初始页 `LISTEN` 用 `new EventOption(this, null, key)` 变灰，但仍可夺印；初始页没有离开。选项描述只放效果，叙事放各场景的 `pages.*.description`；场景文字用 `[gold]`/`[purple][sine]`/`[blue][jitter]`/`[red]` 重点特效。初始夺印选项带 `HoverTipFactory.FromCard<UnknownBrand>()`。
- **背景接法**：Act1 用 `EventAssetProfile(InitialPortraitPath: "res://images/bg_mad_cultist.png")`，默认 `DefaultEventLayout`/`Portrait` 即可把 2048×1152 16:9 图全屏显示；不需要自定义 `BackgroundScenePath` 或布局场景。原版 `eventbg` 2.13:1 只作参照。
- **删牌预览（1.1.0 口径）**：`RemoveFromDeck(card)` 使用默认 `showPreview=true`，显示原版卡牌预览/动画；2026-12-18 曾用 `showPreview: false` 隐藏牌名，1.1.0 按用户要求改回，避免玩家不知道删了哪张。`EventModel.Rng.NextItem` 取 `Owner.Deck.Cards.Where(c => c.IsRemovable)`；测试 HP 80→74、牌组 10→9。
- **未知烙印→吞噬烙印+**：`AfterActEntered` 中 `CurrentActIndex == 1`、`Pile.Type == PileType.Deck`；`CreateCard<DevouringBrand>` → `CardCmd.Upgrade` → `PlayerCmd.CompleteQuest(this)` → `CardCmd.Transform` 实测 `act 2` 后 DEVOURING_BRAND upgrades=1、0 费。注意 TestPilot `state` 的 `name` 对升级卡会重复显示一个 `+`（实际卡面/`play_card` 结果是「吞噬烙印+」），以卡面为准。
- **吞噬烙印效果**：`ModPowerTemplate` + `PowerAssetProfile` 给自定义图标（`images/powers/devouring_brand_power.png`，用户提供的 1024×1024 白底红旋涡去背并缩放到 256×256），否则会显示 `missing_power`；`AfterDamageGiven` 中按 `BlockedDamage`/`UnblockedDamage` 分别给格挡/1 层再生，实测 5 格挡+1 生命伤害→+5 格挡+1 再生，全格挡 10→+6 格挡且不再生。
- **本轮证据**：`out\DevouringVoid\2026-12-18-phase2-act2`（Act1 新流程初始/夺印终页、Act2 阅读/伸入、幻象/遗物；旧流程证据仍在 `2026-12-18-phase2-act1`）。已实测：初始二选一、听后继续/离开、离开终页、夺印终页。尚未测：连续多次倾听、无牌可删、降级、多人/存档、多段攻击/荆棘边界。

---

## 38. 第二阶段 Act2「考古遗迹」、诅咒雕像与幻象（2026-12-18）

- **Act2 事件**：`ArchaeologicalRuins`，ID `DEVOURING_VOID_EVENT_ARCHAEOLOGICAL_RUINS`；`IsAllowed` 检查每名玩家至少 2 张 Attack/Skill/Power。初始「阅读手稿 / 伸入裂缝」二选一，完成后都 `SetEventFinished`，不额外加离开选项。
- **阅读手稿**：`CardSelectCmd.FromDeckGeneric(Owner, new CardSelectorPrefs(L10NLookup("...pages.READ.selectionPrompt"), 2), c => c.Type is Attack or Skill or Power)`；只对 `!CostsX` 且当前基础费用 > 0 的牌 `SetCustomBaseCost(base-1)`，并 `AddKeyword(Ethereal)`。实机痛击 2→1、打击 1→0，两张都出现虚无；选牌窗口正确显示「选择2张牌」。
- **伸入裂缝**：`RelicCmd.Obtain<CursedArtifact>(Owner)` + `CreateCard<Illusion>` + `CardPileCmd.Add(..., PileType.Deck)`；实机遗物列表出现诅咒雕像、牌组 10→11 含幻象，完成后只有「继续」。
- **诅咒雕像**：`AfterCardExhausted` 给主人进入消耗堆的牌 `AddKeyword(Ethereal)`；`AfterAutoPostPlayPhaseEntered` 从 `PileType.Exhaust` 选带 Ethereal 的 Attack/Skill 且非 Unplayable，`Rng.CombatCardSelection.NextItem` 后 `CardCmd.AutoPlay(choiceContext, card, null)`。实机打出死光后结束回合，死光（原无虚无）被自动打出，额外 -5 HP 并生成牌；由此确认遗物标记和自动出牌链路。
- **幻象**：`AfterCardDrawn` 仅 `card == this` 且自己已在手牌时触发；遍历当时手牌，跳过 X、无费用/不可打出的牌，用 `RunState.Rng.CombatEnergyCosts.NextInt(4)` + `SetThisTurnOrUntilPlayed`。实机 `draw 5` 抽到幻象后，已用手牌费用出现 0/2/3 变化。注意 `NCard.FindOnTable` 视觉动画。
- **测试入口坑**：Act2 地图界面有时没有可用的 `Back`/`cancel`，可用顶栏 `Map` 按钮切换关闭；别误以为事件没进入（`room=EventRoom` 且 `EventContainer` 存在）。
- **待测**：Act2 出现条件（牌组不足 2 张）、0/X 费、非 Attack/Skill/Power 过滤、存读档、多人、无候选/过滤、多回合；幻象后续抽牌不重复影响、X/不可打出跳过。

---

## 39. 事件选项卡牌悬停提示修复（2026-12-18 22:50）

- **问题**：Act1「夺取印记」和 Act2「伸入裂缝」原先只对选项传 `HoverTipFactory.FromCard<T>()` 一个卡牌预览，用户鼠标悬停时没有看到提示。
- **修复**：新增 `EventCardHoverTips.For<T>()`：
  - `HoverTipFactory.FromCardWithCardHoverTips<T>()` 提供卡牌预览和关键词提示；
  - 额外加一个文本 `HoverTip`，标题/说明直接取卡牌本地化：`new HoverTip(new LocString("cards", card.Id.Entry + ".title"), card.Description)`。
  - 注意 `CardModel.Title` 是已格式化 string，而 `HoverTip` 的双参数重载需要 `LocString` 标题；用 `card.Description` 时可直接传 LocString。
- **验证**：给 TestPilot bridge 增加只触发 `MouseEntered` 的 `hover` 命令，避免点击选项。实机 2560×1440 验证：
  - Act1：悬停「夺取印记」显示「未知烙印」卡牌预览 + 「不能被打出」+ 卡名/说明文本；
  - Act2：悬停「伸入裂缝」显示「幻象」卡牌预览 + 「永恒」「不能被打出」+ 卡名/说明文本。
  - 证据：`out\DevouringVoid\2026-12-18-cards\hover_act1_unknown_brand_2560x1440.png`、`hover_act2_illusion_2560x1440.png`。
- **环境限制**：本机通过 Win32 SetCursorPos/mouse_event 注入鼠标悬停时，游戏未进入 `_isHovered`；bridge 的 `hover` 命令直接发 `MouseEntered` 是可靠的替身验证方式。
