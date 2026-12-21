# FTK 目标实体过滤 Mod（《为了吾王》初代无障碍辅助插件）

[English](README.md) | [简体中文](README.zh-CN.md)

一款面向《为了吾王》（初代）的**零接触**、**中英双语**、模块化 BepInEx 5 无障碍辅助 Mod，用于彻底替换或视觉屏蔽 `Category-LR01`（`TargetEntity` 目标实体）敌人，同时保证战斗逻辑、血条显示、鼠标选中与存档兼容性完好无损。

> **零接触无障碍原则**：本项目所有公开文档、C# 源码、FOMOD 安装向导、玩家配置文件及运行日志中均**绝不出现**任何敏感生物名称、图片或外形描述。全部游戏内部匹配 ID 均静默隔离于 `rules/ftk-category-lr01.rules.json`，玩家无需打开规则文件即可安全安装使用。

## 架构设计（`Core + Variants`）
本项目是「开源 Mod 协作与双语发布模板」的 **0 号试点工程**：
- **`core/FTKTargetEntityFilter.Core`（统一内核）**：负责外部规则包加载、双语本地化（`en-US` / `zh-CN`）、配置管理以及全程兜底的**视觉与头像安全网**（柔和半透明 3D 几何占位体 + 2D 未知图标拦截）。
- **`variants/modules/SpawnReplacement`（可插拔单人刷怪替换模块）**：直接从大地图刷怪池、随从池、固定敌人组、地牢遭遇及已有旧存档加载中，将核心 `TargetEntity` 智能替换为同区域、同地形、同等级的正常敌人。
- **`variants/presets/`（FOMOD 开箱预设）**：
  1. **单人刷怪池替换（推荐）**：直接将核心目标实体替换为正常同区域敌人，同时保留视觉安全网兜底。
  2. **联机纯视觉安全网（多人安全）**：不改动刷怪池以保证 100% 联机同步，纯客户端隐藏原模型并显示半透明几何占位体与 2D 未知图标。
  3. **严格全分组模式**：同时启用核心组 + 扩展组 A（混合型变体及对话头像）+ 扩展组 B（主题装备人形单位）。

## 安装方式
1. 先将 **BepInEx 5（Windows x64）** 解压安装至《为了吾王》游戏根目录（`FTK.exe` 所在目录）。
2. **方式 A — Vortex / Mod Organizer 2（推荐）**：导入 `FTKTargetEntityFilter-v1.0.0-FOMOD.zip`，在向导中选择“单人刷怪池替换”或“联机纯视觉安全网”即可。
3. **方式 B — 手动安装**：直接将 `FTKTargetEntityFilter-v1.0.0-Standalone.zip` 解压覆盖至游戏根目录。

## 验证与无接触测试
1. 启动游戏进入主菜单后，查看 `BepInEx/LogOutput.log` 中出现 `FTK Target Entity Filter` 加载成功日志。
2. **不遭遇目标实体的安全测试方法**：
   - 打开 `BepInEx/config/com.eyelocal.ftk.targetentityfilter.cfg`（不含任何敏感 ID）。
   - 临时设置 `CustomTestReplaceEnemyIds = skellyA,banditA` 可测试刷怪池替换为其他正常敌人；或临时设置 `CustomTestVisualEnemyIds = banditA` 可测试 3D 几何占位体与 2D 头像替换。
   - 验证完成后清空对应测试项即可。

## 本地构建与打包
```powershell
powershell -ExecutionPolicy Bypass -File packaging/scripts/verify-locales.ps1
powershell -ExecutionPolicy Bypass -File packaging/scripts/build-and-deploy.ps1
powershell -ExecutionPolicy Bypass -File packaging/scripts/package-release.ps1
```

## 开源协议
基于 [MIT License](LICENSE) 开源发布。
