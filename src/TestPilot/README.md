# TestPilot

用 DSH 驱动《杀戮尖塔 2》mod 测试的测试套件：**眼睛和手**。
眼睛 = 读游戏状态（谁在场、金币、遗物、界面按钮、事件）；手 = 直接点游戏内控件。

上游工具是 `sts2-mcp` 0.1.0（MIT，https://github.com/MrNice/sts2-modding-kit），
其中 `Sts2Bridge` 以 dev mod 形式装进游戏，进程内点击 + 读状态，外部通过 127.0.0.1 + token 控制。

## 目录

```text
src\TestPilot\
├─ _env.ps1        # 环境变量 + Invoke-Sts2 / Start-TestCopy / Set-ModEnabled
├─ plans\          # 场景脚本（sts2-mcp plan 的 JSON steps）
├─ assert\         # 断言脚本（PowerShell，读游戏/RelicTrade 的 JSONL 日志）
├─ out\            # 运行产物（截图、结果），可随时删
├─ tool\sts2-mcp\  # 驱动（含 bridge-src）
├─ cache\          # bridge 编译缓存
└─ docs\           # development.md（开发文档）+ handoff.md（历史）
```

## 能力速查

| 想做什么 | 命令 |
|---|---|
| 看界面文字/价格/提示（带坐标） | `call texts {"max":50}` |
| 点按钮/卡片/商品 | `call press {"id":"..."}`（优先按登记 id，返回 `added/removed` 变化） |
| 登记被测 mod 的控件 | `TestPilot.Api.Register(node, "rt_my_relic_0", "relic_slot", "{\"relic\":\"BURNING_BLOOD\"}")` |
| 读取已登记目标 | `call targets` |
| 清悬停提示（防吞点击） | `call clear_hover` |
| 点击前校验文字 | `press {"id":"...","expectText":"交换"}` |
| 界面兜底（无路可走时） | `call classify` / `call fallback {"pick":N}` |
| 战斗读状态/出牌/结束回合 | `call state` / `call play_card` / `call end_turn` |
| 读 mod 注册的状态 | `call query {"what":"states"}`（同 `state.modStates`） |
| 等回合/等战斗结束 | `call wait_for {"kind":"my_turn","timeoutSeconds":20}` |
| 药水使用/丢弃 | `call potion {"action":"use","index":0,"target":0}` |
| 直接加状态（buff） | `call power {"id":"STRENGTH","amount":100,"target":0}` |
| 本地化导出（给 WikiIndex） | `call locdump {"tables":"cards,relics,potions,powers,monsters,static_hover_tips,enchantments,afflictions,characters,events,ancients,acts,epochs"}` |
| 模型元数据导出（给 WikiIndex） | `call modelinfo` |
| 美术资源导出（给 WikiIndex） | `call assetdump {"outDir":"...","kinds":"card,relic,potion,character,monster,epoch,ancientmap,runhistory,ancientbg","maxWidth":512}` |
| 清理残留指向/弹窗 | `call cancel` |
| 指向目标的卡面预览数值 | `call preview_card {"handIndex":2,"ally":1}` |
| 渲染层卡面预览（读屏） | `call aim_card {"handIndex":2,"ally":1}` |
| 战斗冒烟 | `scenarios\combat-smoke.ps1` |
| 断言库 | `assert\TestPilotAssert.ps1`（用法见 `assert\README.md`，离线自检 `assert\self-test.ps1`） |
| 单人测试环境 | `scripts\singleplayer.ps1`（prepare/mods/start/run/stop/status；说明见 `docs\singleplayer-setup.md`） |
| 多人测试环境 | `scripts\multiclient.ps1`（说明见 `docs\multiclient-setup.md`） |

**bridge 只在测试时安装**：`Start-TestCopy` 会复制到 `Mods\Sts2Bridge`，`Stop-TestCopies` 会删除；
正常游玩不会出现在模组管理里（其他 mod 正常游玩请用 release 构建）。

**测试结果归档**：见 `out\README.md`；每个被测 mod 用 `out\<ModName>\<日期>-<标签>\`，
TestPilot 基础冒烟在 `out\_base\`，永久保留、只增不删。其他 mod 也可以直接往自己的子目录写结果。

被测 mod 引用 `Sts2Bridge.dll` 后即可登记；完整接口见 `docs/development.md` §8。

## 运行方式（不搬游戏文件、不碰真实存档）

1. `Sts2Bridge`（和被测 mod）放在 `<游戏目录>\Mods\`，这是唯一需要装进游戏的东西。
2. 用 `--force-steam=off --clientId=1001/1002` 起多开副本；每个 clientId 对应
   `%APPDATA%\SlayTheSpire2\default\<clientId>` 的**独立测试档案**，不碰 profile1。
3. 外部用 `sts2-mcp call <命令>` / `sts2-mcp plan <文件>` 驱动；它们只读
   `%APPDATA%\SlayTheSpire2\bridge\instances\*.json` 并连本机 TCP，不需要写游戏目录。

## 已踩过的坑

- 新测试档案第一次启动时会弹「是否加载 mod」并可能重启退出；先让档案就绪
  （`mod_settings.mods_enabled=true`、`seen_ea_disclaimer=true`）再起副本。
- `Sts2Bridge` 需要 `--force-steam=off` 或 `--sts2-bridge` 才启用。
- RelicTrade 依赖 JmcModLib（Steam 创意工坊目录 `steamapps\workshop\content\2868840\3747526103`），
  离线模式不会挂载创意工坊，需要把 JmcModLib 复制进 `Mods\`。
- DSH 在工作区里的可执行文件会被降为 Low 完整性；`sts2-mcp` 的 `call/plan`
  只读 + TCP，不受影响，但 `launch` 这类要写游戏目录的命令不行，故本套件不用 `launch`。
