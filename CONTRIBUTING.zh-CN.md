# 贡献指南

[English](CONTRIBUTING.md) | [简体中文](CONTRIBUTING.zh-CN.md)

欢迎参与共建！本项目采用 **「共享内核 + 独立变体（Core + Variants）」** 架构，确保理念不同的作者可以低冲突、长期协作。

## 贡献路径
1. **修复 Bug 与跨版本兼容（`core/`）**
   - 保持 `core/` 精简与接口向后兼容。
   - 代码内禁止硬编码面向用户的文本，请同步写入 `locales/en-US.json` 与 `locales/zh-CN.json`。
2. **轻度理念分叉（`variants/presets/`）**
   - 数值预设、开关组合或视觉样式差异请放入 `variants/presets/`，并在 `packaging/fomod/ModuleConfig.xml` 中注册可选项。
3. **重度机制分叉（`variants/modules/`）**
   - 若涉及完全不同的玩法路线或替换机制，请基于 `core/` 接口新建独立变体模块，不要破坏 `core/` 默认体验。
4. **多语言协作（`locales/`）**
   - `en-US.json` 与 `zh-CN.json` 为强制基准语言，必须保持 100% 键名与占位符对齐。
   - 欢迎补充更多社区语言文件（如 `ja-JP.json`、`de-DE.json` 等）。

## 提交 PR 前自检
```powershell
powershell -ExecutionPolicy Bypass -File packaging/scripts/verify-locales.ps1
```
- 严禁提交任何受版权保护的游戏原生 DLL（如 `Assembly-CSharp.dll`、`UnityEngine*.dll`）。
- 若使用 AI Agent 辅助开发，请确保遵循 `AGENTS.md` 中的边界与脱敏规范。
