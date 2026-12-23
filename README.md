# FTK Target Entity Filter (Accessibility Mod for For The King)

[English](README.md) | [简体中文](README.zh-CN.md)

A **zero-contact**, **bilingual**, modular BepInEx 5 accessibility mod for *For The King* (1st game) that removes or visually replaces `Category-LR01` (`TargetEntity`) enemies without breaking combat logic, health bars, mouse targeting, or save compatibility.

> **Zero-Contact Accessibility Principle**: No sensitive names, trigger images, or physical descriptions appear anywhere in public documentation, C# source code, FOMOD installer screens, player config files, or runtime logs. All internal asset matching rules are isolated inside `rules/ftk-category-lr01.rules.json`.

## Architecture (`Core + Variants`)
Built on the **Open Mod Collaboration & Bilingual Publishing Template**:
- **`core/FTKTargetEntityFilter.Core`**: Protected shared kernel providing rule pack loading, bilingual localization (`en-US` / `zh-CN`), configuration management, and an always-on **Visual & Portrait Safety Net** (3D translucent geometric placeholders + 2D unknown-target portrait interception).
- **`variants/modules/SpawnReplacement`**: Pluggable single-player variant module that directly replaces core `TargetEntity` entries across overworld spawn pools, crews, enemy sets, dungeons, encounters, and existing loaded saves with normal same-biome, level-matched enemies.
- **`variants/presets/`**: Ready-to-use FOMOD configuration presets:
  1. **Single-Player Spawn Replacement (Recommended)**: Replaces core `TargetEntity` units in spawn pools with normal biome-matched enemies + keeps visual safety net active.
  2. **Co-op Visual Safety Net (Multiplayer-Safe)**: Leaves spawn pools untouched for 100% co-op sync, replacing 3D models with soft translucent geometric placeholders and 2D portraits with unknown-target icons.
  3. **Strict All-Groups Protection**: Enables Core + Extended Group A (hybrid variants & dialogue portraits) + Extended Group B (themed humanoid units).

## Installation
1. Install **BepInEx 5 (Windows x64)** into your *For The King* root directory (`FTK.exe`).
2. **Option A — Vortex / Mod Organizer 2 (Recommended)**: Install `FTKTargetEntityFilter-v1.0.0-FOMOD.zip` and pick your preferred preset in the guided installer.
3. **Option B — Manual Standalone**: Extract `FTKTargetEntityFilter-v1.0.0-Standalone.zip` directly into your *For The King* root folder.

## Verification & 2-Step In-Game Testing (v1.1.0)
No `.cfg` editing or game restarts required:
1. Launch *For The King* and load any save (or start a new run).
2. Press **`F8`** to open the compact test panel (or press **`F9`** directly) to toggle **All-Enemies Visual & Portrait Test** live, cycle placeholder shapes (`Capsule` / `Cube` / `Sphere` / `Cylinder`), and check live sanitized replacement counters.
3. Press **`F9`** again to restore original visuals cleanly. Press **`F10`** after any `.cfg` edit to hot-reload.

*(Advanced)* You can also set `CustomTestVisualEnemyIds = *` or `CustomTestReplaceEnemyIds = skellyA,banditA` in `BepInEx/config/com.eyelocal.ftk.targetentityfilter.cfg`.

## Building From Source
```powershell
powershell -ExecutionPolicy Bypass -File packaging/scripts/verify-locales.ps1
powershell -ExecutionPolicy Bypass -File packaging/scripts/build-and-deploy.ps1
powershell -ExecutionPolicy Bypass -File packaging/scripts/package-release.ps1
```

## License
Released under the [MIT License](LICENSE).
