# sts2-mods

《杀戮尖塔 2》(Slay the Spire 2) 的 Mod 源码与测试组件。

作者：**Axian**

---

## 包含内容

| 项目 | 类型 | 说明 |
|---|---|---|
| [`src/RelicTrade/`](src/RelicTrade/README.md) | Mod | 遗物交易。已发布 0.1.0，创意工坊 `3854831833` |
| [`src/TeamRevive/`](src/TeamRevive/README.md) | Mod | 战斗中复活队友。已发布 0.1.0，创意工坊 `3855579090` |
| [`src/AncientEventMod1_DevouringVoid/`](src/AncientEventMod1_DevouringVoid/README.md) | Mod | 先古事件 mod1「虚空噬灭 / Void Devourer」：9 件先古遗物、1 件事件遗物、5 张卡牌、2 个事件、1 种附魔。已发布，创意工坊 `3857149163` |
| [`src/TestPilot/`](src/TestPilot/README.md) | 测试组件 | 游戏内"眼手"原语：读状态、点击、出牌、卡面预览、截图 |

每个项目的构建方式、依赖与已知问题以该项目 `README.md` 与 `docs/development/handoff.md` 为准。

## 不包含内容

本仓库只放源码与文档。以下内容**不在仓库内**，需要自备或在本地生成：

- 开发工具链（.NET SDK、Godot、反编译器、NuGet 包缓存）
- 游戏本体、游戏素材、本地化导出与反编译产物（版权归 Mega Crit，不随仓库分发）
- 构建产物（`bin/`、`obj/`、`.godot/`、`*.pck`）与发布包
- 创意工坊上传工具、术语索引工具等本地自用工具
- 工坊凭据、日志、测试证据、玩家存档

## 构建环境

| 项 | 要求 |
|---|---|
| 系统 | Windows（本项目在 Windows 10 22H2 上开发） |
| .NET SDK | 9.x |
| Godot | 4.5.1 stable **mono** |
| 游戏 | Slay the Spire 2（Steam） |
| 依赖库 | RitsuLib（工坊 `3747602295`）、JmcModLib（工坊 `3747526103`） |

工具链路径由各项目 `local.props`（不入库）或环境变量指定，仓库内不写死任何本机路径。
工作区路径含空格，命令请加引号。

> **NuGet 包源**：`NuGet.Config` 把包源固定为 `nuget.azure.cn`（Azure 中国镜像），
> 在中国大陆网络下更稳定，其他地区可能较慢或无法访问。如有问题，可本地改用官方源
> `https://api.nuget.org/v3/index.json`，或直接删除该文件以使用默认源。
>
> **解决方案文件**：`STS2Mods.sln` 收录 `RelicTrade` 与 `TeamRevive`（均为
> `Godot.NET.Sdk/4.5.1` + `net9.0`；`TestPilot` 是脚本组件，不属于 .NET 项目）。
> sln 的 `Debug` 映射到项目的 `Debug`，`Release` 映射到项目的 `ExportRelease`
> （Godot SDK 的配置集是 `Debug;ExportDebug;ExportRelease`，没有标准的 `Release`）。
> 正式发布仍需通过 Godot 导出完成。

## 版本与发布

- 版本管理用 **commit + tag**，`src/<ModName>/` 是源码唯一位置。
- 工坊发布成功后打附注标签。仓库含多个 Mod，**标签按 Mod 分命名空间**（`<ModName>/v<version>`），
  说明里带工坊 ID：

  ```text
  RelicTrade/v0.1.0   RelicTrade 0.1.0, workshop 3854831833
  TeamRevive/v0.1.0   TeamRevive 0.1.0, workshop 3855579090
  ```

- 发布与改可见性属于对外操作，需明确授权后执行。

## 版权

- 本仓库代码与文档版权归作者所有，暂未声明开源许可证。
- 《Slay the Spire 2》游戏本体、游戏素材与本地化文本版权归 **Mega Crit** 及原权利方所有；
  本仓库不包含上述素材，也不对其主张任何权利。
