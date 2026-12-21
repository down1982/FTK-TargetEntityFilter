# Contributing Guide

[English](CONTRIBUTING.md) | [简体中文](CONTRIBUTING.zh-CN.md)

Thank you for contributing! This project follows a **Shared Core + Divergent Variants** architecture so contributors with different design philosophies can collaborate smoothly.

## How to Contribute
1. **Bug Fixes & Core Compatibility (`core/`)**
   - Keep `core/` minimal and strictly backward-compatible.
   - Avoid hardcoding user-facing text; add semantic keys to both `locales/en-US.json` and `locales/zh-CN.json`.
2. **Configuration Presets (`variants/presets/`)**
   - For balance tweaks, style differences, or playstyle presets, add a preset folder and expose it as an option in `packaging/fomod/ModuleConfig.xml`.
3. **Heavy Feature Variants (`variants/modules/`)**
   - For substantially different gameplay mechanics or replacement strategies, implement a standalone module referencing `core/` interfaces instead of altering default `core/` behavior.
4. **Translations (`locales/`)**
   - `en-US.json` and `zh-CN.json` are mandatory baseline locales and must stay 100% key-aligned.
   - Additional community locales (e.g. `ja-JP.json`, `de-DE.json`) are welcome!

## Pre-PR Checks
Run the automated verification script before submitting:
```powershell
powershell -ExecutionPolicy Bypass -File packaging/scripts/verify-locales.ps1
```
- Never commit copyrighted game assemblies (`Assembly-CSharp.dll`, `UnityEngine*.dll`).
- Follow `AGENTS.md` for all accessibility and sanitization guidelines.
