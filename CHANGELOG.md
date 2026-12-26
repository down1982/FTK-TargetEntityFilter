# Changelog

[English](CHANGELOG.md) | [简体中文](CHANGELOG.zh-CN.md)

All notable changes to this project will be documented in this file.

## [1.2.0] - 2026-12-26
### Fixed
- Replace overworld units after tile placement and before model generation. Terrain and realm checks also apply to mappings and fallbacks.
- Select from the game pool by level, realm and tile. Optional groups stay out of replacement candidates even when their filtering is off.

## [1.1.0] - 2026-12-23
### Added
- Built-in in-game test toolkit (`F8` panel, `F9` one-key all-enemies visual test toggle + clean restore, `F10` config hot-reload, live placeholder shape cycling).
- Live sanitized telemetry counters (`Spawn`, `Visual`, `Portraits`) and verbose logging for visual/portrait replacements.
- Wildcard `CustomTestVisualEnemyIds = *` support for effortless testing without guessing enemy IDs.
### Fixed
- `Language = auto` now prioritizes `Application.systemLanguage` on Unity 2017 Mono so Chinese players get `zh-CN` automatically.

## [1.0.0] - 2026-12-21
### Added
- Migrated `FTKTargetEntityFilter` to the standardized `Core + Variants + Locales + Rules + Packaging` architecture.
- Isolated `Category-LR01` internal matching rules into `rules/ftk-category-lr01.rules.json` so player `.cfg` files remain 100% zero-contact.
- Separated the single-player smart biome/level spawn-pool replacement engine into a pluggable variant module (`FTKTargetEntityFilter.Variant.SpawnReplacement.dll`).
- Added runtime `en-US` and `zh-CN` localization with automated CI key parity and sanitization guardrails.
- Added Vortex / MO2 FOMOD installer manifests, 3 playstyle presets, and bilingual Nexus BBCode generator.
