Relic Trade - 0.1.0 发布说明（开发用安装脚本，仅本地）

正式安装
--------
工坊订阅，或把 RelicTrade\（RelicTrade.json / .dll / .pck）复制到
  <游戏目录>\Mods\RelicTrade\
依赖 RitsuLib 0.6.18+ 与 JmcModLib 1.10.0+（工坊订阅），不需要单独的 BaseLib。

本目录的 install.bat / uninstall.bat
-----------------------------------
仅用于开发机快速部署/回滚，不是发布安装方式：
  install.bat   会备份并覆盖 Mods\RelicTrade 和 Mods\STS2-RitsuLib，然后复制当前构建；
  uninstall.bat 按 install_state.txt 回滚。
发布包（content\）里不得包含这些脚本。

模组设置
--------
设置 -> 模组设置 -> Relic Trade（JmcModLib 管理）：
  Enable trade price   是否收费
  Base price           首次交换总价（0-200，10 一档）
  Price increase       每次成功交换后增加的总价（0-100，10 一档）
  Unlimited trades     开启后，有帐篷的玩家交易成功后重新出现“交换”选项
配置由 JmcModLib 持久化；联机时以主机配置为准。

测试热键（仅 TEST_BUILD 构建）
-----------------------------
热键只在当前聚焦的游戏窗口生效；改状态的操作只由主机执行。
  Ctrl+F6  当前战斗敌人设为 1 HP（仅 host/单机）
  Ctrl+F7  当前战斗敌人直接死亡（host）
  Ctrl+F8  给所有玩家添加测试遗物（已有则跳过）
  Ctrl+F9  开关自动 1 HP（默认关闭；host 按会同步）

测试日志（仅 TEST_BUILD）
------------------------
游戏根目录\RelicTradeTest\run_<时间>_<角色>_<NetId>_<后缀>.log
每个客户端一个文件；一行一个 JSON 对象。

错误报告（发布版也有）
--------------------
只有 Mod 自身致命错误时生成，不上传；通过 ModStorage 写到
  mod_data\relictrade-<hash>\errors\RelicTradeError_<时间>.txt
