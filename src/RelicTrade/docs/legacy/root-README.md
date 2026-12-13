# Slay the Spire 2 · RelicTrade Mod 开发环境

当前目录只保留 **RelicTrade** 一个 Mod 项目。

| 项目 | 目录 | 目标 | 状态 |
|---|---|---|---|
| `RelicTrade` | `src/RelicTrade` | 联机休息处与队友交换遗物 | 测试版核心闭环已接上，待真实联机验证 |

游戏：Steam **v0.114.0 public-beta**  
路径：`D:\Game\Steam\steamapps\common\Slay the Spire 2`

---

## 1. 测试版（历史，0.1.0 发布后不再使用）

> 以下为 0.1.0 发布前的测试包安装方式，仅作历史参考。正式安装请用工坊订阅或把
> `RelicTrade\` 复制到 `Mods\`；发布包为 `dist\RelicTrade-v0.1.0.zip`。

- 测试包：`dist\RelicTradeTest-v0.1.0.zip`（已移除）
- 覆盖式安装/卸载：解压到游戏根目录，运行 `install.bat` / `uninstall.bat`
- 依赖：RitsuLib 0.6.18（包内）+ **JmcModLib 1.10.0（工坊，包内不覆盖）**
- Mod 列表显示：`Relic Trade`（版本 `0.1.0`）
- 测试日志：`游戏根目录\RelicTradeTest\run_<时间>_<角色>_<NetId>_<后缀>.log`（仅 TEST_BUILD）
- 错误报告：`ModStorage` 的 `errors/RelicTradeError_<时间>.txt`（不上传）

### JmcModLib 模组设置

不开发单独设置界面。配置字段用 JmcModLib 的 `[Config]` 扫描：

- `Enable trade price`（开关）
- `Base price`（0–200，10 一档）
- `Price increase`（0–100，10 一档）
- `Unlimited trades`（开关）

入口在 JmcModLib 的 **设置 → 模组设置 → Relic Trade**。  
代码：`src/RelicTrade/RelicTradeCode/Trade/TradeSettings.cs`。

---

## 2. 工具

| 工具 | 版本 | 位置 |
|---|---|---|
| .NET SDK | 9.0.305 | `tools/dotnet`（工作区隔离） |
| Godot | 4.5.1 stable Mono | `tools/godot` |
| RitsuLib | 0.6.18 / compat 0.114.0 | NuGet + 游戏 `Mods/STS2-RitsuLib` |
| JmcModLib | 1.10.0 | 工坊 `3747526103` |
| ilspycmd | 9.1.0 | `tools/ilspy` |
| 游戏 API 文档 | `sts2.xml` | `游戏目录/data_sts2_windows_x86_64/sts2.xml` |

---

## 3. 目录

```text
Mods/
├─ STS2Mods.sln                 # 只含 RelicTrade
├─ docs/                        # 设计、实现规格、美术、本地化
├─ packaging/                   # 测试版安装包模板
├─ scripts/                     # build / deploy / launch / verify
├─ src/RelicTrade/              # 唯一 Mod 项目
└─ tools/                       # dotnet / godot / ilspy / 缓存
```

---

## 4. 构建与部署

```bat
scripts\build.bat -Project RelicTrade -Deploy
```

或：

```bat
scripts\build.bat -Project RelicTrade
scripts\deploy.bat -Projects RelicTrade
```

产物：

- `src/RelicTrade/.godot/mono/temp/bin/Debug/RelicTrade.dll`
- 游戏 `Mods/RelicTrade/RelicTrade.dll`
- pck：`src/RelicTrade/.godot/...` 导出后复制到 `Mods/RelicTrade/RelicTrade.pck`

构建脚本会绕开 DSH 沙箱对游戏目录的写入限制：先编译到工作区，再由 `deploy.ps1` 复制。

### 本地化硬规则

**不要**在 pck 里放 `localization/<lang>/settings_ui.json` 或 `rest_site_ui.json`。  
这两个文件名和原版表同名，会覆盖原版表，导致设置/休息处菜单显示原始 key。

- 所有 Mod 文案放在唯一的 `trade_ui.json`；
- 休息处标题通过 RitsuLib `IModRestSiteOptionCustomTitle` 从 `trade_ui` 读取；
- 导出前运行：

```powershell
powershell -ExecutionPolicy Bypass -File scripts\verify-localization.ps1
```

---

## 5. 启动与日志

```bat
scripts\launch-debug.bat
```

游戏日志：

```text
%APPDATA%\SlayTheSpire2\logs\godot.log
```

---

## 5.1 本地双开与测试热键

本机已实测 `-fastmp` 可用：host 和 client 两个进程都能启动，客户端会收到 `Players: 2` 并进入大厅。

**复用同一个存档：**

```bat
scripts\start-local-both.bat
```

它会先启动 host 的多人菜单；请在主机窗口选 **Load/读取存档**，进入大厅后回到命令行按任意键，再启动 client。  
`--fastmp=join` 是 load-join，客机启动太早会报 `NotInSaveGame`，所以不能和主机菜单同时开。

**开一局新游戏：**

```bat
scripts\start-local-both-new.bat
```

或分开：

```bat
scripts\start-local-host.bat
scripts\start-local-client.bat
```

热键只在**当前聚焦的游戏窗口**生效，不会全局同时触发两个窗口。改游戏状态的热键只在 host/singleplayer 执行，客户端通过正常同步收到结果。

| 热键 | 功能 |
|---|---|
| `Ctrl+F6` | 当前战斗所有敌人设为 1 HP（仅 host/单机；双开请优先用自动 1 HP） |
| `Ctrl+F7` | 当前战斗所有敌人直接死亡 |
| `Ctrl+F8` | 给所有玩家添加测试遗物（已有则跳过） |
| `Ctrl+F9` | 开关自动 1 HP；**默认关闭**，在 host 按会在 host/client 两端同步开关 |

`Ctrl+F8` 的 host / client 清单不同：

- **Host**：
  - Common：`Strawberry`、`StrikeDummy`、`Whetstone`
  - Uncommon：`Permafrost`、`Pear`
  - Rare：`OldCoin`
  - Event：`SwordOfStone`（`ElitesDefeated=4`）、`Byrdpip`
  - Shop：`MysticLighter`、`Kifuda`
  - Ancient：`LoomingFruit`、`SandCastle`、`ToyBox`
- **Client**：
  - `BurningBlood`、`FestivePopper`、`Anchor`、`Vajra`、`GremlinHorn`、`Girya`、`MiniatureTent`、`HandDrill`、`PumpkinCandle`

`Ctrl+F8` 在 host 按；各端会按同一份 host/client 映射更新本地所有玩家副本。

## 6. 工坊 Mod 的本地文件在哪里？

分两处：

1. **本地 Mod**（手动安装/开发版）：
   ```text
   游戏目录\Mods\<ModId>\
   ```
   例如 `Mods\RelicTrade`、`Mods\STS2-RitsuLib`。

2. **Steam 创意工坊 Mod**：
   ```text
   <Steam库>\steamapps\workshop\content\2868840\<工坊ID>\
   ```
   本机是：
   ```text
   D:\Game\Steam\steamapps\workshop\content\2868840\
   ```
   例如 JmcModLib：
   ```text
   D:\Game\Steam\steamapps\workshop\content\2868840\3747526103\
   ```

所以游戏 `Mods` 文件夹里只看到少数几个本地 Mod 是正常的；大多数订阅 Mod 在 `steamapps\workshop\content\2868840`，由游戏/Steam 直接加载，不会复制到 `Mods`。

---

## 7. 重要提醒

- 游戏 EA 期更新后，先升级 RitsuLib / JmcModLib 和 manifest 的 `min_game_version`。
- `RelicTrade` 依赖 RitsuLib 0.6.18、JmcModLib 1.10.0；发布前确认 `dependencies[].min_version`。
- 测试日志只在 `TEST_BUILD` 编译时存在；正式构建不写休息处日志。
- 遇到菜单显示原始 key，先检查 pck 是否混入了 `settings_ui.json` / `rest_site_ui.json`。
