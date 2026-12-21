# 更新日志

[English](CHANGELOG.md) | [简体中文](CHANGELOG.zh-CN.md)

本项目的所有重要变更都会记录在此文件中。

## [1.0.0] - 2026-12-21
### 新增
- 将 `FTKTargetEntityFilter` 迁移至标准化四层架构（`Core + Variants + Locales + Rules + Packaging`）。
- 将 `Category-LR01` 内部匹配规则彻底物理隔离至 `rules/ftk-category-lr01.rules.json`，玩家 `.cfg` 配置文件完全实现零接触脱敏。
- 将单人同区域/同等级刷怪池替换引擎拆分为可插拔独立变体模块（`FTKTargetEntityFilter.Variant.SpawnReplacement.dll`）。
- 接入运行时 `en-US` 与 `zh-CN` 双语本地化加载器，以及 CI 双语键对齐与脱敏红线校验。
- 新增 Vortex / MO2 FOMOD 图形化安装向导、3 套开箱预设与双语 Nexus BBCode 自动生成脚本。
