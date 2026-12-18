# 虚空噬灭 / Void Devourer

> 《杀戮尖塔 2》Mod：**先古事件系列 mod1**。在**第三层**的起始先古节点加入一名原创先古之民「**噬灭虚空 / Devouring Void**」。
> 克苏鲁触须 + 黑洞天体 + 对人类心智的侵蚀，当前共 **9 件先古遗物 + 1 件事件遗物 / 5 张卡牌 / 2 个事件 / 1 种新附魔**。

- ModId：`DevouringVoid`
- 项目目录：`src/AncientEventMod1_DevouringVoid`
- 作者：**Axian**
- 目标游戏版本：**0.115.0**
- 前置：**RitsuLib 0.6.18**（工坊 `3747602295`），不依赖 JmcModLib
- 工坊：`3857149163`（标题「虚空噬灭 Void Devourer」，2026-12-16 20:06 `public` 上传 1.0.0，
  20:36 更新 1.0.1，22:11 更新 1.0.2，2026-12-19 01:53 更新 1.1.0；中英双语标题/描述，无标签）
- 状态：**正式版 1.1.0（已上传 Steam，工坊 `3857149163`）**。第二阶段 Act1/Act2、未知烙印/吞噬烙印、幻象、诅咒雕像已实现并实测主流程；第一阶段原有 T01–T18 与 2026-12-16 两批平衡改动已实测。包含 **RitsuLib 模组设置中的两个正式功能开关**（Act3 强制先古、本幕第二个问号强制对应模组事件，均默认关闭）与**主机权威同步**；测试日志/摄影命令不包含在正式构建。1.1.0 另修复倾听删牌不显示预览动画、幻象离手后费用未恢复。剩余待测见 [docs/development/handoff.md](docs/development/handoff.md) 与 [docs/development/test-plan.md](docs/development/test-plan.md)；宣传图/封面在 `docs/art/promo/`，新版工坊预览/描述在 `src/ModUpload/DevouringVoid/`。
- **第二阶段（2026-12-18）**：Act1「癫狂教徒」、Act2「考古遗迹」、未知烙印、吞噬烙印、诅咒雕像、幻象已全部实现并实测主流程；见 [docs/gameplay/phase-2-design.md](docs/gameplay/phase-2-design.md)。

## 强制第三层出现噬灭虚空（RitsuLib 模组设置）

- 入口：**RitsuLib → 模组设置 → 噬灭虚空 / Devouring Void → 功能开关 / Features → 强制第三层出现噬灭虚空**。
- 默认**关闭**；开启后只对**开新局**生成的第三层先古生效（已有 run 不追溯）；关闭后走原版随机池。
- 持久化位置：`user://DevouringVoid/settings.txt`。
- **多人游戏**：**以主机为准**。主机开局前用 RitsuLib Sidecar 广播自己的开关值；客户端只采用主机值，本地开关只影响单人。广播不能到达所有玩家时主机也放弃本次强制。仅覆盖开局时已连接的玩家（未做 late-join 重发）。

---

## 保证本幕第二个问号触发模组事件（RitsuLib 模组设置）

- 入口：**RitsuLib → 模组设置 → 噬灭虚空 / Devouring Void → 功能开关 / Features → 保证本幕第二个问号触发模组事件**。
- 默认**关闭**；**不改地图**。开启后，本幕进入的第二个 `?` 会被强制解析成事件：Act1 触发「癫狂教徒」，Act2 触发「考古遗迹」（仅当所有玩家满足 Act2 的 `IsAllowed` 条件时）。
- 第一个 `?` 若也是事件，会先把对应的模组事件移到事件池末尾保留给第二个 `?`；事件池其余顺序不变。
- 持久化位置：`user://DevouringVoid/settings_second_unknown.txt`。
- **多人游戏**：与 Act3 开关共用主机权威广播；建议开局前设置。若广播失败，主机也不启用该强制。

---

## 文档索引

| 文档 | 内容 |
|---|---|
| [docs/README.md](docs/README.md) | 文档总索引 |
| [docs/gameplay/current-design.md](docs/gameplay/current-design.md) | **第一阶段玩法规格**：先古、9 件遗物、2 张卡、1 种附魔 |
| [docs/gameplay/phase-2-design.md](docs/gameplay/phase-2-design.md) | **第二阶段设计（2026-12-18 定稿；Act1/Act2 及配套内容均已实现，部分边界待测）** |
| [docs/development/onboarding.md](docs/development/onboarding.md) | 环境、路径、构建、调试、开发约定 |
| [docs/development/architecture.md](docs/development/architecture.md) | 每个机制对应哪个原生 API、联机/存档、风险登记 |
| [docs/development/ui-and-assets.md](docs/development/ui-and-assets.md) | 美术资源清单（17 必需 + 1 可选）、路径与占位方案 |
| [docs/art/prompts.md](docs/art/prompts.md) | 每张美术资源最终采用的生成提示词 |
| [docs/development/lessons.md](docs/development/lessons.md) | 已核实的引擎事实与踩过的坑 |
| [docs/development/handoff.md](docs/development/handoff.md) | 当前状态、待定项、下一步 |
| [docs/development/test-plan.md](docs/development/test-plan.md) | 测试用例（1–8 分组）与实测状态 |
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

- **卡**：寄生脐带（状态，假升级上限 +2）、死光（技能牌）、未知烙印（任务牌）、吞噬烙印（事件能力牌）、幻象（诅咒）
- **事件**：Act1「癫狂教徒」、Act2「考古遗迹」
- **事件遗物**：诅咒雕像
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
- 本 mod 的 9 件先古遗物、1 件事件遗物、5 张卡牌、2 个事件、1 种附魔与先古之民均为原创设计。
