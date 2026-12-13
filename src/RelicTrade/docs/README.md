# Relic Trade 文档索引

本目录是 `src/RelicTrade` 的完整交接文档；运行时代码/PNG/本地化在上一级。

## 开发与交接

| 文档 | 内容 |
|---|---|
| [development/onboarding.md](development/onboarding.md) | 新开发者/新会话：环境、绝对路径、构建、API 索引、官方/前置 Mod 文档 |
| [development/architecture.md](development/architecture.md) | 交易状态机、Sidecar 协议、Commit、超时/断线/碰撞、UI 生命周期、计数持久化、并发守卫 |
| [development/ui-and-assets.md](development/ui-and-assets.md) | UI 函数、面板/按钮/遗物格、PNG 路径、9-patch、稀有度颜色、资源规范 |
| [development/testing-and-logs.md](development/testing-and-logs.md) | 测试构建、热键、多开、日志字段、发布前必跑、测试归档 |
| [development/lessons.md](development/lessons.md) | 踩坑记录与技术规范（Godot/同步/本地化/构建/发布打包） |
| [development/handoff.md](development/handoff.md) | 发布状态、已验证项、已知限制、构建/发布入口、下一步 |

## 玩法与规格

- [gameplay/current-design.md](gameplay/current-design.md) — 合并版当前玩法/规则；已按实际实现修正旧 v5/规格中的过期内容

> 旧《玩法 v5》《实现规格 v1》中的有效规则已合并到本文档；过期/未实现内容已剔除，旧副本不再保留在交接目录。

## 美术

- [art/README.md](art/README.md) — 组件图、布局稿、运行时 PNG 规格
- [art/layout-spec.md](art/layout-spec.md) — 文本槽位/字号/宽度
- `art/*.png` — 设计稿和预览；运行时不加载
- `art/*.py` — 设计资产生成脚本

## 本地化

- [localization/README.md](localization/README.md)
- [localization/usage.md](localization/usage.md) — 141 条文案的分级/接线策略
- [localization/RelicTrade-strings.txt](localization/RelicTrade-strings.txt)
- `localization/tables/*.json` — 文案表副本

## 归档

- [legacy/root-README.md](legacy/root-README.md) — 交接前的根目录 README，仅历史参考
- `language.txt` — 历史 UTF-8/BOM 说明
