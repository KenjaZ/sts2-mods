# Team Revive

Slay the Spire 2 联机 Mod：**战斗中队友倒地后可被救起**。队友 HP 归 0 时不死，血条变成会衰减的紫色“复活条”；队友用单体攻击/毒/灾厄牌把它打空即可复活，复活次数越多，下一次复活条上限越低。

- Mod id：`TeamRevive`
- 显示名：`Team Revive`
- 中文名：濒死复活
- 版本：`0.1.0`（正式版；2026-12-13 2/3/4 人实测通过复活/毒/灾厄/JMC 参数）
- 依赖：`STS2-RitsuLib 0.6.18`、`JmcModLib 1.10.0+`（设置页）
- 目标游戏版本：0.115.0
- 工坊：`3855579090`（标题「战斗复活 TeamRevive」，2026-12-13 21:45 `public` 上传，
  21:51 重传移除测试脚手架与日志的构建；中英双语标题/描述，无标签）

## 设置（JmcModLib）

游戏内：设置 → 模组设置 → Team Revive。

- **启用队友复活**：总开关。
- **复活条下限为 1**：关闭后条降到 0 会真死。
- **每回合衰减百分比**：`0–100`，默认 `25`，步进 `1`。
- **多人伤害缩放**：开关，默认开；关闭后 3/4 人攻击按原值扣救援条。
- **复活上限惩罚百分比**：`0–100`，默认 `50`；每多倒地一次，下一次复活条上限按该比例降低。

## 先读什么

| 文档 | 用途 |
|---|---|
| [docs/gameplay/current-design.md](docs/gameplay/current-design.md) | 玩法规则（复活条数值、衰减、倍率、边界） |
| [docs/development/architecture.md](docs/development/architecture.md) | 实现规格：钩子、补丁、状态机、联机、风险 |
| [docs/development/handoff.md](docs/development/handoff.md) | 当前状态与下一步 |
| `战斗中复活队友_玩法.txt` | 原始需求，保留原样 |

## 手动安装包

```text
dist\TeamRevive-v0.1.0.zip   ← 当前正式发布
└─ TeamRevive\
   ├─ TeamRevive.json      Mod 清单（依赖 RitsuLib ≥0.6.18、JmcModLib ≥1.10.0）
   ├─ TeamRevive.dll
   └─ TeamRevive.pck       本地化文案
```

安装：关闭游戏，把 `TeamRevive\` 整个复制到 `<游戏目录>\Mods\`，启动后在 设置 → 模组 确认启用。
联机要求双方 Mod 集合与版本一致，否则握手阶段 `ModMismatch` 踢人。

## 构建

```powershell
$root = 'D:\DSH Workspace\Mods'
$env:DOTNET_CLI_HOME = "$root\tools\dotnet-home"
$env:NUGET_PACKAGES = "$root\tools\nuget-packages"
$env:APPDATA = "$root\tools\appdata\Roaming"
$env:LOCALAPPDATA = "$root\tools\appdata\Local"
$env:NO_PROXY='*'; $env:HTTP_PROXY=''; $env:HTTPS_PROXY=''

& "$root\tools\dotnet\dotnet.exe" build "$root\src\TeamRevive\TeamRevive.csproj" `
  -c Debug -m:1 -p:UseSharedCompilation=false `
  -p:CopyModOnBuild=false -p:RunPckExport=false -p:RitsuLibAutoCopy=false
```

- `RitsuLibAutoCopy=false` 必须带，否则 NuGet 包会尝试改写游戏目录里的 RitsuLib。
- 产物在 `src\TeamRevive\.godot\mono\temp\bin\Debug\TeamRevive.dll`。

### 导出 pck（改了本地化/资源才需要）

```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
$env:DOTNET_ROOT = "$root\tools\dotnet"
& "$root\tools\godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe" `
  --headless --path "$root\src\TeamRevive" --export-pack "BasicExport" "$root\dist\TeamRevive\TeamRevive.pck"
```

### 部署

把 `TeamRevive.dll` + `TeamRevive.pck` + `TeamRevive.json` 复制到：

```text
游戏目录\Mods\TeamRevive\
```

部署前确认游戏已关闭。新 Mod 默认启用（`settings.save` 的 `mod_list` 没记录时视为启用）。

## 硬规则

1. 不新增卡牌/角色/遗物/药水；只复用原版资源。
2. 文案只放 `team_revive_ui.json`，不得新建与原版同名的 `settings_ui.json` / `rest_site_ui.json`。
3. 玩法先改 `current-design.md`，实现改动记 `architecture.md`。
4. 不走“真死”路线：队友是被死亡拦截拦下来的，牌库/遗物订阅都不重建。
5. 不复制第三方 Mod 代码；同类 Mod 只用于确认钩子可用性。

## ⚠️ 联机状态（2026-12-13）

**2026-12-13 双人实测通过**（MechaKnight Elite，1001 host + 1002 client）：

- 倒地锁血、复活条显示、扣条/衰减、打空复活（治疗 + 清 doom/标记）；
- 复活时挂隐藏的 `ReviveExtraTurnPower`（复刻原版 `ExtraTurnPower`），由原版在玩家回合结束时开启额外回合，不显示额外回合图标；
- 濒死期间拒绝新牌进入手牌/抽牌/弃牌堆（`CardInsertBlockPatch`，不烧牌、不清空原有牌堆）。

实测：4 张 BURN 全部被拦、1002 牌堆无 BURN、两次复活均进入额外回合（手牌 5/能量 3/可出牌）；详见 `src/TestPilot/out/TeamRevive/2026-12-13-revive-flow/`。

**仍需处理**：E4 定义、F16 非毒无来源伤害误判风险、J2 断线 resync。
2026-12-13 第二轮已通过 N8（琥珀香不叠加）与 F1-F4；目标白名单已加，FEAR 等纯 debuff 不再可指向；Osty 宠物攻击已支持（POKE -6），ByrdSwoop 正常。派生灾厄报告层已修：荒疫打击 -18、死神形态+打击 -12；救援伤害数字显示总扣条（18/12）；左上角 HUD 同步。

毒/灾厄新规则（2026-12-13）：直接毒/灾厄不再按多人倍率缩放；毒改为原生挂毒、在倒地者回合开始 tick 时扣条；复活时清除毒/灾厄；攻击附带的灾厄=攻击数值（随攻击缩放）。
方案 3 的“清手牌 + Exhaust 禁塞牌”已回退，不要照抄；新的额外回合实现见 `docs/development/architecture.md` §19。
