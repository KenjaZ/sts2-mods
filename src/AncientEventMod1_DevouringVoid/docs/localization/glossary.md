# 术语与翻译规范

> 本项目跨 4 张本地化表（`ancients` / `relics` / `cards` / `enchantments`），
> 且设定是「克苏鲁 + 黑洞」的混合体，**必须先锁词根，再写文案**，否则 9 件遗物会各写各的。

最后更新：2026-12-18

---

## 1. 三条硬规则

1. **「噬灭之触」的"触"是触须（tentacle）**，**禁止**译成 `Touch`。用 `Devouring Tentacle` 或 `Tentacle of Devouring`。
2. **「噬灭」不要全用 `Devour`**。中文"噬灭"= 吞噬 + 湮灭双义。三组各取一支词根，见 §3。
3. **中文优先沿用原稿用词**，不要"优化"成更通俗的说法：「胞衣」不改成「胎盘」，「脐带」不改「脐绳」，「癫狂」不改「疯狂」。

---

## 2. 主体命名

| 中文 | 英文 | ID / 备注 |
|---|---|---|
| 噬灭虚空（先古之民） | Devouring Void | `DEVOURING_VOID` |
| 先古事件mod1 虚空噬灭（Mod 显示名） | Void Devourer | ModId `DevouringVoid`；项目目录 `AncientEventMod1_DevouringVoid` |
| 噬灭（附魔） | Devour | `DEVOUR` |
| 噬灭之触（遗物） | Devouring Tentacle | `DEVOURING_TENTACLE` |
| 诡异脐带（遗物） | Crawling Umbilical | `CRAWLING_UMBILICAL` |
| 旧日胞衣（遗物） | Elder Afterbirth | `ELDER_AFTERBIRTH` |
| 寄生脐带（卡） | Parasitic Umbilical | `PARASITIC_UMBILICAL`（2026-12-15 由「脐带寄生 / Umbilical Parasite / `UMBILICAL_PARASITE`」改名） |

> ⚠ 命名撞车提示：「噬灭虚空」/「噬灭」/「噬灭之触」共用"噬灭"词根，玩家容易糊。
> 若后续要拆开，建议**只保留先古之民与附魔的"噬灭"**，遗物改名（例：`虚空之触`）。
> 现在按原稿执行，不改。

---

## 3. 三组词根

| 组 | 中文意象 | 英文词根 | 理由 |
|---|---|---|---|
| 触须组 | 血肉、寄生、克苏鲁 | `Devour-` / `Crawl-` / `-birth` | 吞噬与孕育的生理恐怖 |
| 天体组 | 黑洞、引力、坍缩 | `Accretion` / `Singularity` / `Gravity` | 天文术语，冷硬、非人格化 |
| 影响组 | 心智侵蚀、幻象 | `Maddening` / `Unravel` / `Blind` | 作用于人的感官与判断 |

---

## 4. 遗物对照

### 4.1 触须组

| 中文 | 英文 | 说明 |
|---|---|---|
| 噬灭之触 | Devouring Tentacle | "触"= 触须。**禁用** `Touch` 系任何译法（`Touch of Devour` / `Devouring Touch` 都错） |
| 诡异脐带 | Crawling Umbilical | "诡异"取 `Crawling`（蠕动的）而非 `Weird`；备选 `Uncanny Umbilical` |
| 旧日胞衣 | Elder Afterbirth | `Elder` 呼应克苏鲁的 Elder Thing；"胞衣"= `Afterbirth`，不要用 `Placenta` |

### 4.2 天体组

| 中文 | 英文 | 说明 |
|---|---|---|
| 异形构造体 | Aberrant Construct | `Aberrant` 兼有"异常/非欧几里得"意味；不要用 `Alien` |
| 极聚化能量 | Accretion Energy | `Accretion` 是黑洞吸积盘术语，比 `Condensed` 精确 |
| 超引力核心 | Supergravity Core | `Supergravity` 是物理学术语，不用 `Hyper Gravity` |

### 4.3 影响组

| 中文 | 英文 | 说明 |
|---|---|---|
| 疑团碎屑 | Mystery Debris | 原文"疑团"指认知上的谜，"碎屑"是物质残留；备选 `Debris of Doubt` |
| 癫狂回响 | Maddening Echo | `Maddening` 是克苏鲁体系惯用词 |
| 盲目之种 | Blind Seed | 保留"种"（Seed）的双关：播下的、会长大的 |

---

## 5. 卡牌与附魔

| 中文 | 英文 | 要点 |
|---|---|---|
| 寄生脐带 | Parasitic Umbilical | 中文改为「寄生脐带」后英文同步 `Parasitic Umbilical`（形容词前置，保留 `Umbilical`；卡图文件 `umbilical_parasite.png`，升级图 `umbilical_parasite_1.png` / `_2.png`） |
| 死光 | Death Ray | 中文"死光"本身是旧科幻译名，英文对应 `Death Ray`，不要意译成 `Fatal Light` |
| 噬灭（附魔） | Devour | 附魔名用动词原形，和原版 `Sharp` / `Nimble` / `Spiral` 词性一致 |

---

## 6. 关键词对照（避免误译）

| 中文（官方） | 英文（官方枚举） | 备注 |
|---|---|---|
| 消耗 | `Exhaust` | `CardKeyword.Exhaust` |
| 虚无 | `Ethereal` | `CardKeyword.Ethereal` |
| 保留 | `Retain` | `CardKeyword.Retain` |
| 重放 | `Replay` | **不是 `CardKeyword`**，走 `BaseReplayCount` / `EnchantPlayCount` |
| 无实体 | `Intangible` | `IntangiblePower` |
| 混乱 | `Confused` | `ConfusedPower`；本项目"本回合混乱"是**每张牌独立随机费**，不是这个 Power |
| 再生 | `Regen` | `RegenPower` |
| 不可打出 | `Unplayable` | `CardKeyword.Unplayable` |
| 力量 | `Strength` | `StrengthPower` |
| 附魔 | `Enchantment` | |

> 遇到中文术语先查工作区 `wiki_lookup` 工具，不要凭记忆写 ID。

---

## 9. 第二阶段新增命名（2026-12-18 已实现）

| 中文 | 英文（拟定） | 类型 / 备注 |
|---|---|---|
| 癫狂教徒 | Mad Cultist | Act1 事件；`Mad Cultist` |
| 考古遗迹 | Archaeological Ruins | Act2 事件；`Archaeological Ruins` |
| 诅咒雕像 | Cursed Statue | 事件遗物；`Cursed Statue` |
| 幻象 | Illusion | 诅咒牌；原稿“低语 / Whisper”作废，最终名只用「幻象」 |
| 未知烙印 | Unknown Brand | 任务牌；Act2 转化为升级版吞噬烙印 |
| 吞噬烙印 | Devouring Brand | 事件能力牌；原稿“诅咒印记”作废；升级版 `Devouring Brand+` |

> 第二阶段的两个“烙印”固定译作 **Brand**（Unknown Brand / Devouring Brand），不要再用 Mark；
> 2026-12-18 图片版新增“攻击对生命造成伤害 → 1 层再生”，再生用 `RegenPower`。

### 9.1 第二阶段参考术语

| 中文 | 英文 | 用途 |
|---|---|---|
| 惊逃 | `Stampede` | 结束回合后自动打出手牌，`AfterAutoPostPlayPhaseEntered` 参考 |
| 真理石板 | `Tablet of Truth` | 隐藏随机选牌/升级的参考（不展示具体牌） |
| 滑脚木桥 | `Slippery Bridge` | 反复失去生命/移除牌的流程参考；本模组倾听改为全随机且隐藏 |
| 寻龙尺 | `Dowsing` | 任务牌完成并转成另一张牌的参考 |
| 富足 | `Abundance` | 寻龙尺的转化结果；任务牌转化参考 |

---

## 7. 禁用词

- ❌ **任何用 `Touch` 表达"触须"的译法**（`Devouring Touch` / `Touch of the Void` 都错）
- ❌ `Placenta`（"胞衣"用 `Afterbirth`）
- ❌ `Alien`（"异形"用 `Aberrant`）
- ❌ `Weird` / `Strange`（"诡异"用 `Crawling` / `Uncanny`）
- ❌ `Madness` 作遗物名（用 `Maddening`，形容词更符合原版命名调性）
- ❌ 任何"可爱化/通俗化"的改写（如"小触手""怪脐带"）

---

## 8. 本地化表归属

| 内容 | 表名 | 键格式 |
|---|---|---|
| 先古之民 | `ancients` | `<ANCIENT_ID>.title` / `.epithet` / `.pages.INITIAL.description` / `.pages.INITIAL.options.<OPTION>` / `.pages.DONE.description` / 对话 `talk` 键 |
| 遗物 | `relics` | `<RELIC_ID>.title` / `.description` |
| 卡牌 | `cards` | `<CARD_ID>.title` / `.description` |
| 附魔 | `enchantments` | `<ENCHANT_ID>.title` / `.description` |

> 具体键名以 RitsuLib `ModAncientEventTemplate.ModOptionKey()` 与游戏实际读取为准；
> 首次实现时用 `wiki_lookup` + 反编译核对一遍再定稿。
