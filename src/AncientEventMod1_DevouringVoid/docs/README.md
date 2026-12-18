# 文档索引

> 本项目文档遵循工作区规范（`docs/development/*`、`docs/gameplay/*`）。
> 修改规则见 [../README.md](../README.md) 与工作区《工作区项目必读须知.md》。

最后更新：2026-12-18

---

## 按用途

### 我要知道"这个 mod 到底是什么"

→ [gameplay/current-design.md](gameplay/current-design.md)

第一阶段核心内容：先古之民设定与登场文本、9 件先古遗物的三组划分与逐条效果、2 张卡、1 种附魔、
选项抽选规则、已定口径、明确的非目标。

→ [gameplay/phase-2-design.md](gameplay/phase-2-design.md)

第二阶段设计（2026-12-18 定稿；**Act1/Act2 及配套内容已全部实现并实测主流程**）：Act1「癫狂教徒」、Act2「考古遗迹」、
未知烙印→吞噬烙印+、幻象、事件遗物诅咒雕像。当前完整内容为 9 件先古遗物 + 1 件事件遗物、5 张卡牌、2 个事件、1 种附魔。

### 我要开始写代码

→ [development/implementation-plan.md](development/implementation-plan.md)（**任务表：T01–T23 已完成；第二阶段任务见「阶段 5」**）
→ [development/onboarding.md](development/onboarding.md)（环境与构建）
→ [development/architecture.md](development/architecture.md)（每个机制对应哪个原生 API）
→ [development/lessons.md](development/lessons.md)（别重复考古）

### 我要画图 / 换美术

→ [art/asset-generation-brief.md](art/asset-generation-brief.md)（**交给美术 AI 的 18 张逐张规格**）
→ [art/prompts.md](art/prompts.md)（每张图最终采用的生成提示词）
→ [development/ui-and-assets.md](development/ui-and-assets.md)（路径、尺寸、占位方案）

### 我要写文案 / 翻译

→ [localization/glossary.md](localization/glossary.md)

### 我要接手这个项目

→ [development/handoff.md](development/handoff.md)
→ [development/test-plan.md](development/test-plan.md)（测试用例与实测状态）

---

## 目录约定

```text
docs/
├─ development/     环境、架构、资源、测试、坑、交接
├─ gameplay/        玩法规格（当前设计）
├─ localization/    术语与翻译规范
└─ art/             设计稿与占位图生成脚本（.gdignore，不进 pck）
```

> `docs/.gdignore` 保证 docs 下的图片不会被 Godot 导入进 pck。

---

## 文档维护规则

- **改了玩法** → 必须同步 `gameplay/current-design.md`。
- **改了实现路径或新增补丁** → 同步 `development/architecture.md`。
- **新增资源/改尺寸** → 同步 `development/ui-and-assets.md`。
- **新发现的引擎事实** → 同步 `development/lessons.md`。
- **状态或未完成项变化** → 同步 `development/handoff.md`。
- 文档里不要留"已不存在的类/API/计划当现状"；计划要标 `待定` / `未实现`。
