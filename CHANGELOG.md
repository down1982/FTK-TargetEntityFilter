# Changelog

[English](CHANGELOG.md) | [简体中文](CHANGELOG.zh-CN.md)

All notable changes to this project will be documented in this file.

## [1.0.0] - 2026-12-21
### Added
- Migrated `FTKTargetEntityFilter` to the standardized `Core + Variants + Locales + Rules + Packaging` architecture.
- Isolated `Category-LR01` internal matching rules into `rules/ftk-category-lr01.rules.json` so player `.cfg` files remain 100% zero-contact.
- Separated the single-player smart biome/level spawn-pool replacement engine into a pluggable variant module (`FTKTargetEntityFilter.Variant.SpawnReplacement.dll`).
- Added runtime `en-US` and `zh-CN` localization with automated CI key parity and sanitization guardrails.
- Added Vortex / MO2 FOMOD installer manifests, 3 playstyle presets, and bilingual Nexus BBCode generator.
