# TestPilot 断言库（Phase 1）

被测 mod 的测试脚本可以 dot-source 本库，直接用统一的读取 / 断言 / 等待 / 报告原语，不必各自解析 JSON。

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
. 'D:\DSH Workspace\Mods\src\TestPilot\assert\TestPilotAssert.ps1'
```

前置：TestPilot bridge 已在运行（`Start-TestCopy` 后连上游戏副本）。
若 `sts2-mcp.exe` 不在默认位置，先 `Set-TpCli -Path '<...>\sts2-mcp.exe' -Player 1001`。

## 快速示例

```powershell
$t = Start-TpSuite -Name 'TeamRevive-F1' -OutDir "$TestPilotRoot\out\TeamRevive\2026-12-13-f1"

Wait-TpUntil -Suite $t -Name '轮到玩家' -Timeout 20 { (Tp-Get 'combat.side') -eq 'Player' }

$before = Tp-PowerAmount -Who 1 -Name 'DownedPower' -Field 'BarCurrent'
Invoke-Tp play_card '{"handIndex":2,"ally":1}' | Out-Null
$after = Tp-PowerAmount -Who 1 -Name 'DownedPower' -Field 'BarCurrent'

Expect-Delta -Suite $t -Name '复活条扣 5' -Before $before -After $after -Delta -5
Expect-Equal -Suite $t -Name '玩家 2 未获得中毒' -Expected $null -Actual (Tp-PowerAmount -Who 1 -Name 'PoisonPower')
Complete-TpSuite -Suite $t -Exit
```

`-Exit` 会在有失败时让脚本以非 0 退出，适合 CI/一键回归。

## 原语

| 函数 | 作用 |
|---|---|
| `Invoke-Tp -Command <cmd> [-Json '{}'] [-Player 1001]` | 调用 bridge 命令并返回解析后的 JSON |
| `Tp-State [-Detail summary\|full] [-Player]` | 取 `state` |
| `Tp-Get '<path>' [-State $s]` | 按路径取值，支持 `players[0].hp`、`combat.hand[1].name` |
| `Tp-Power -Who 1 -Name 'DownedPower'` | 找第一个名字包含该串的 power |
| `Tp-PowerAmount -Who 1 -Name 'DownedPower' -Field 'BarCurrent'` | 读 power 的字段（默认 `amount`） |
| `Tp-Player -Index 1` | 取 `state.players[1]` |
| `Start-TpSuite -Name -OutDir` | 开一轮断言会话并建输出目录 |
| `Expect-True / Expect-Equal / Expect-Contains / Expect-Delta / Expect-Match` | 记录 PASS/FAIL（失败继续，最后统一汇总） |
| `Expect-PowerAmount / Expect-NoPower` | 高频 power 断言（按名字模糊匹配） |
| `Expect-RenderedContains` | 卡面渲染文本包含某段文字/数字 |
| `Wait-TpUntil -Suite $t -Name -Timeout -Condition { ... }` | 轮询条件，替代 `Start-Sleep`；超时记 FAIL |
| `New-TpSnapshot` / `Compare-TpSnapshot -Before -After -Ignore 'screen*','floor'` | 拍快照、列出变化字段（抓“多扣/没扣/多改”） |
| `Complete-TpSuite -Suite $t [-Exit]` | 写 `summary.json` + `summary.md`，返回/退出码 |

## P2：游戏相关助手

| 函数 | 作用 |
|---|---|
| `Tp-Card -Name '打击'` / `Tp-Card -Index 2` | 按名字（子串）或索引找手牌，返回卡对象 |
| `Tp-Hand` | 当前手牌数组 |
| `Tp-Enemy -Name '噬尸'` / `Tp-Enemy -Index 0` | 按名字/索引找敌人 |
| `Tp-Preview -HandIndex 2 -Ally 1` | 指向目标时的模型数值（`values` / `baseValues`） |
| `Tp-RenderedText -HandIndex 2 -Ally 1` | 指向目标时**卡面渲染文本**（内部走 `aim_card`） |

示例（TeamRevive N1/F1 场景）：

```powershell
$card = Tp-Card -Name '打击'
$r = Tp-RenderedText -HandIndex $card.index -Ally 1
Expect-RenderedContains -Suite $t -Name '卡面显示减伤后数值' -Rendered $r -Text '3'

Expect-NoPower -Suite $t -Name '倒地者没有中毒' -Power 'Poison' -Who 1
Expect-PowerAmount -Suite $t -Name '复活条 75' -Power 'DownedPower' -Who 1 -Field 'BarCurrent' -Expected 75
```

## 约定

- 报告输出到传入的 `-OutDir`；建议放在 `out\<ModName>\<日期>-<标签>\`，与归档约定一致。
- 断言失败不会中断测试（默认继续跑完），最后汇总；需要立即停就自己 `if (...) { exit 1 }`。
- `Compare-TpSnapshot` 的 `path` 形如 `.combat.players[0].hp`，可用通配符忽略易变字段：
  ```powershell
  Compare-TpSnapshot -Before $b -After $a -Ignore '*.screen', '*.floor', '*.hand*'
  ```
- 路径大小写按 JSON 字段原样；数组索引用 `[n]`。
- 这是**只读**辅助库：不替被测 mod 决定“什么叫对”，也不改游戏状态。
- 本机 PowerShell 是 5.1：**含中文的脚本请存成 UTF-8 with BOM**，否则中文会乱码；
  `TestPilotAssert.ps1` / `self-test.ps1` 已带 BOM。

## 离线自检

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
& 'D:\DSH Workspace\Mods\src\TestPilot\assert\self-test.ps1'
```

自检不依赖游戏/CLI，覆盖路径解析、power 读取、快照 diff、断言与报告写出。

## 后续（Phase 3）

- 快照持久化（`Save-TpSnapshot` / 与旧快照对比）。
- 多副本助手（默认玩家、批量对两个副本做同一断言）。
- plan 的 `expect` 与断言库互通（可选）。
