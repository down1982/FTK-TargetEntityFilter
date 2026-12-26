# FTK 目标实体过滤 Mod（《为了吾王》初代无障碍辅助插件）

[English](README.md) | [简体中文](README.zh-CN.md)

一款面向《为了吾王》（初代）的**零接触**、**中英双语**、模块化 BepInEx 5 无障碍辅助 Mod，用于彻底替换或视觉屏蔽 `Category-LR01`（`TargetEntity` 目标实体）敌人。

> **零接触无障碍原则**：本项目所有公开文档、C# 源码、FOMOD 安装向导、玩家配置文件及运行日志中均**绝不出现**任何敏感生物名称、图片或外形描述。全部游戏内部匹配 ID 均静默隔离于 `rules/ftk-category-lr01.rules.json`，玩家无需打开规则文件即可安全安装使用。

## 架构设计（`Core + Variants`）
本项目是「开源 Mod 协作与双语发布模板」的 **0 号试点工程**：
- **`core/FTKTargetEntityFilter.Core`（统一内核）**：负责外部规则包加载、双语本地化（`en-US` / `zh-CN`）、配置管理以及全程兜底的**视觉与头像安全网**（柔和半透明 3D 几何占位体 + 2D 未知图标拦截）。
- **`variants/modules/SpawnReplacement`（可插拔单人刷怪替换模块）**：直接从大地图刷怪池、随从池、固定敌人组、地牢遭遇及已有旧存档加载中，将核心 `TargetEntity` 智能替换为符合条件的原生敌人。
- **`variants/presets/`（FOMOD 开箱预设）**：
  1. **单人刷怪池替换（推荐）**：直接将核心目标实体替换为符合条件的原生敌人，同时保留视觉安全网兜底。
  2. **联机纯视觉安全网**：不改动刷怪池，纯客户端隐藏原模型并显示半透明几何占位体与 2D 未知图标。
  3. **严格全分组模式**：同时启用核心组 + 扩展组 A（混合型变体及对话头像）+ 扩展组 B（主题装备人形单位）。

## 单人大地图替换（v1.2.0）

读档时按实际格子的海陆类型和区域筛选游戏已开放的单位。先匹配同级，再依次查找相差 1 级、2 级的候选。同级优先当地专属单位，海面同等条件下优先水域专属单位。新区域刷怪还会检查昼夜。

- 同一格子在规则和候选池相同的情况下重复读档结果一致。不同位置可以出现不同单位，候选少时仍可能重复。
- 手动映射可指定其他等级，仍需符合地图限制。兜底也要通过地形、区域和等级检查。没有合法候选时保留视觉保护。
- 地牢、随从和固定编队等缺少大地图格子信息的路径沿用原有逻辑。运行时替换不会永久清除存档中的原始记录。请保持插件启用，升级前备份存档。
- 验证原生替换时打开 F8 查看刷怪计数，保持 F9 全敌视觉测试关闭。

## 安装方式
1. 先将 **BepInEx 5（Windows x64）** 解压安装至《为了吾王》游戏根目录（`FTK.exe` 所在目录）。
2. **方式 A — Vortex / Mod Organizer 2（推荐）**：导入 `FTKTargetEntityFilter-v1.2.0-FOMOD.zip`，在向导中选择“单人刷怪池替换”或“联机纯视觉安全网”即可。
3. **方式 B — 手动安装**：直接将 `FTKTargetEntityFilter-v1.2.0-Standalone.zip` 解压覆盖至游戏根目录。

## 实机测试（v1.2.0，免改配置免重启）
1. 启动《为了吾王》并加载任意存档（或新开一局）。
2. 按 **`F8`** 打开极简测试面板（或直接按 **`F9`**）：可一键开关**全敌视觉与头像测试**、实时切换占位体形状（`Capsule` / `Cube` / `Sphere` / `Cylinder`），并查看实时脱敏计数（刷怪/视觉/头像替换次数）。
3. 再按一次 **`F9`** 立即恢复原貌。若手动修改了 `.cfg`，按 **`F10`** 即可热重载生效。

*（进阶）* 也可在 `BepInEx/config/com.eyelocal.ftk.targetentityfilter.cfg` 中设置 `CustomTestVisualEnemyIds = *` 或 `CustomTestReplaceEnemyIds = skellyA,banditA`。

## 本地构建与打包
```powershell
powershell -ExecutionPolicy Bypass -File packaging/scripts/verify-locales.ps1
powershell -ExecutionPolicy Bypass -File packaging/scripts/build-and-deploy.ps1
powershell -ExecutionPolicy Bypass -File packaging/scripts/package-release.ps1
```

## 开源协议
基于 [MIT License](LICENSE) 开源发布。
