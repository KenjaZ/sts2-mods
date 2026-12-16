# 先古事件mod1 虚空噬灭 / Void Devourer

> 《杀戮尖塔 2》Mod：**先古事件系列 mod1**。在**第三层**的起始先古节点加入一名原创先古之民「**噬灭虚空 / Devouring Void**」。
> 克苏鲁触须 + 黑洞天体 + 对人类心智的侵蚀，共 **9 件先古遗物 / 2 张新卡 / 1 种新附魔**。

- ModId：`DevouringVoid`
- 项目目录：`src/AncientEventMod1_DevouringVoid`
- 作者：**Axian**
- 目标游戏版本：**0.115.0**
- 前置：**RitsuLib 0.6.18**（工坊 `3747602295`），不依赖 JmcModLib
- 状态：**全部玩法代码已实现（T01–T18）**；阶段 0/1 与 2026-12-15 r1 的 A/C/D/E 部分已实测；**F/G/H/I/J 组 r2 已实测**；2026-12-16 第一批平衡改动（死光改技能牌、噬灭之触只附魔攻击/技能、盲目之种免疫脆弱/易伤、寄生脐带升级上限 +2）已实测；**同日第二批（旧日胞衣 15 最大生命 + 4 再生、异形构造体 0 费本场战斗、超引力核心击杀或击破格挡）已编码部署但未实机**；剩余为 B 组其余、高亮/选牌回归与 flavor 文案；美术 17/18（仅缺可选 Mod 封面；房间背景已更新为暖粉橙光版；宣传图/封面预览在 `docs/art/promo/`，未导入）

---

## 文档索引

| 文档 | 内容 |
|---|---|
| [docs/README.md](docs/README.md) | 文档总索引 |
| [docs/gameplay/current-design.md](docs/gameplay/current-design.md) | **玩法规格（唯一来源）**：先古、9 件遗物、2 张卡、1 种附魔 |
| [docs/development/onboarding.md](docs/development/onboarding.md) | 环境、路径、构建、调试、开发约定 |
| [docs/development/architecture.md](docs/development/architecture.md) | 每个机制对应哪个原生 API、联机/存档、风险登记 |
| [docs/development/ui-and-assets.md](docs/development/ui-and-assets.md) | 美术资源清单（17 必需 + 1 可选）、路径与占位方案 |
| [docs/art/prompts.md](docs/art/prompts.md) | 每张美术资源最终采用的生成提示词 |
| [docs/development/lessons.md](docs/development/lessons.md) | 已核实的引擎事实与踩过的坑 |
| [docs/development/handoff.md](docs/development/handoff.md) | 当前状态、待定项、下一步 |
| [docs/development/test-plan.md](docs/development/test-plan.md) | 测试用例（A–N 分组）与实测状态 |
| [docs/localization/glossary.md](docs/localization/glossary.md) | 中英术语与翻译红线 |

---

## 内容概览

**先古之民「噬灭虚空 / Devouring Void」** —— 只在第三层出现（`ActIndex == 2`，id `DEVOURING_VOID`）。

9 件遗物分三组，每次进入**每组各抽 1**，共 3 个选项，选 1 件：

| 组 | 成员 |
|---|---|
| 触须（克苏鲁 / 血肉） | 噬灭之触、诡异脐带、旧日胞衣 |
| 天体（黑洞 / 宇宙） | 异形构造体、极聚化能量、超引力核心 |
| 影响（心智侵蚀） | 疑团碎屑、癫狂回响、盲目之种 |

附带内容：

- **卡**：寄生脐带（状态，假升级上限 +2）、死光（技能牌）
- **附魔**：噬灭（消耗 + 重放 1）

2026-12-16 第一批平衡调整：噬灭之触只给牌库中的未附魔攻击牌/技能牌附魔（能力牌不再附魔）；盲目之种免疫虚弱、脆弱、易伤。
2026-12-16 第二批平衡调整：旧日胞衣改为失去 15 点最大生命值，战斗开始获得 1 层无实体与 4 层再生；异形构造体变为 0 费持续本场战斗；超引力核心在攻击牌杀死敌人或击破敌人格挡时触发。

---

## 构建

需要 `local.props`（已 gitignore）提供 `Sts2Path` 与 `GodotPath`：

```powershell
# $root 指工作区根目录，按本机实际位置填
& "$root\tools\dotnet\dotnet.exe" build "$root\src\AncientEventMod1_DevouringVoid\DevouringVoid.csproj" `
  -c Debug -m:1 -p:UseSharedCompilation=false /nodeReuse:false
```

详见 [docs/development/onboarding.md](docs/development/onboarding.md) §3。

---

## 安装与卸载

- **安装**：工坊订阅，或把 `DevouringVoid\` 整个目录（dll + json + pck）复制到 `<游戏目录>\Mods\`。
- **卸载注意**：存档里会留下本 mod 的遗物/卡/附魔 id，**卸载后读取含有这些内容的旧档可能报错**。
  这是目前不解决的已知限制（原版对 mod 缺失 id 没有通用兜底）。

---

## 版权

- 本仓库代码与文档版权归作者所有。
- 《Slay the Spire 2》游戏本体、素材与本地化文本版权归 **Mega Crit** 及原权利方所有；本仓库不包含上述素材。
- 本 mod 的 9 件遗物、2 张卡、1 种附魔、先古之民均为原创设计。
