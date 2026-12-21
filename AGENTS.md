# AGENTS.md — AI Agent Collaboration Charter

This repository follows the **Open Mod Collaboration & Bilingual Publishing Standard** (`Core + Variants + Locales + Packaging`). All AI agents and human contributors must follow these rules strictly.

## 1. Architecture Boundaries ("Shared Core, Divergent Variants")
- `core/` — **Protected shared kernel.** Keep it minimal, stable, and backward-compatible. Only modify `core/` for shared lifecycle hooks, interfaces, localization, rule loading, or cross-version compatibility fixes.
- `variants/presets/` — **Lightweight divergence.** Configuration presets, visual themes, or difficulty/playstyle toggles belong here and are exposed via FOMOD installer choices. Do not fork code for configuration-only differences.
- `variants/modules/` — **Heavy divergence.** Alternative gameplay mechanics, custom replacement strategies, or competing feature philosophies must be implemented as modular plugins/libraries against `core/` interfaces (or on `variant/<name>` branches), never by breaking `core/` defaults.
- `rules/` — **Externalized rule packs.** Game-specific internal IDs and asset matching rules live strictly here, isolated from public documentation and C# source code.
- `locales/` — **Mandatory bilingual source of truth** (`en-US.json` + `zh-CN.json`).

## 2. Mandatory Bilingual Engineering Standard
- **Zero hardcoded user-facing strings in code.** All configuration descriptions, UI labels, and user-facing log templates must reference semantic keys defined in `locales/en-US.json` and `locales/zh-CN.json`.
- **100% key and placeholder parity.** Every PR adding or editing a key must update both `en-US.json` and `zh-CN.json` with identical keys and `{0}/{1}` format placeholders.
- **Bilingual documentation sync.** Keep `README.md` / `README.zh-CN.md`, `CONTRIBUTING.md` / `CONTRIBUTING.zh-CN.md`, and `CHANGELOG.md` / `CHANGELOG.zh-CN.md` synchronized.

## 3. Zero-Contact Sanitization Guardrail (Accessibility & Safety)
- For accessibility / phobia-safe mods, **never include real trigger creature/object names, raw sensitive keywords, or physical descriptions** in:
  - C# source code, comments, or log messages
  - `README*.md`, `CONTRIBUTING*.md`, `CHANGELOG*.md`, `AGENTS.md`
  - `locales/*.json`
  - `packaging/fomod/*.xml` or `packaging/nexus/*.bbcode.tmpl`
- Always use neutral abstract identifiers (`TargetEntity`, `FilteredUnit`, `Category-*`).
- Raw internal game asset IDs belong **only** inside `rules/*.rules.json`.

## 4. Copyright & Repository Hygiene
- **Never commit game-owned assemblies** (`Assembly-CSharp.dll`, `UnityEngine*.dll`, etc.) or private game assets.
- Use `Directory.Build.props.user` (gitignored) for local game installation paths.

## 5. Required Pre-PR Verification Checklist
Before opening or updating a PR, run:
```powershell
pwsh -File packaging/scripts/verify-locales.ps1
```
(Or `powershell -ExecutionPolicy Bypass -File packaging/scripts/verify-locales.ps1` on Windows PowerShell 5.1.)
If building locally against the target game:
```powershell
powershell -ExecutionPolicy Bypass -File packaging/scripts/build-and-deploy.ps1
powershell -ExecutionPolicy Bypass -File packaging/scripts/package-release.ps1
```
