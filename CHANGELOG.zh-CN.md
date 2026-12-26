# 更新日志

[English](CHANGELOG.md) | [简体中文](CHANGELOG.zh-CN.md)

本项目的所有重要变更都会记录在此文件中。

## [1.2.0] - 2026-12-26
### 修复
- 绑定实际格子后、生成模型前再替换大地图单位。海陆与区域限制也适用于手动映射和兜底。
- 使用游戏候选池，按等级、区域及格子位置选取替代单位。未启用的扩展组也不会被主动选作替代者。

## [1.1.0] - 2026-12-23
### 新增
- 内置游戏内测试工具箱（`F8` 极简面板、`F9` 一键全敌视觉测试与恢复、`F10` 配置热重载、实时切换占位体形状）。
- 实时脱敏计数面板（刷怪替换 / 视觉替换 / 头像替换）及视觉与头像替换的 `VerboseLogging` 日志输出。
- 支持 `CustomTestVisualEnemyIds = *` 通配测试模式，无需猜测敌人 ID。
### 修复
- `Language = auto` 在 Unity 2017 Mono 下优先读取 `Application.systemLanguage`，中文系统自动启用 `zh-CN`。

## [1.0.0] - 2026-12-21
### 新增
- 将 `FTKTargetEntityFilter` 迁移至标准化四层架构（`Core + Variants + Locales + Rules + Packaging`）。
- 将 `Category-LR01` 内部匹配规则彻底物理隔离至 `rules/ftk-category-lr01.rules.json`，玩家 `.cfg` 配置文件完全实现零接触脱敏。
- 将单人同区域/同等级刷怪池替换引擎拆分为可插拔独立变体模块（`FTKTargetEntityFilter.Variant.SpawnReplacement.dll`）。
- 接入运行时 `en-US` 与 `zh-CN` 双语本地化加载器，以及 CI 双语键对齐与脱敏红线校验。
- 新增 Vortex / MO2 FOMOD 图形化安装向导、3 套开箱预设与双语 Nexus BBCode 自动生成脚本。
