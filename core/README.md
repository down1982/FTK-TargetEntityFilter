# Core Layer (`core/`)

Put only high-consensus shared kernel code here:
- Mod entry point & lifecycle hooks
- Shared interfaces for variant modules
- Configuration binding & localization loader
- External rule pack loader

Keep `core/` minimal and backward-compatible. Put divergent features or presets in `variants/`.
