## Summary / 变更摘要
- 

## Architecture Checklist / 架构与规范自检
- [ ] `core/` changes are strictly minimal and backward-compatible (divergent ideas live in `variants/`).
- [ ] No hardcoded user-facing strings in source code (`locales/en-US.json` and `locales/zh-CN.json` updated in lockstep).
- [ ] Bilingual docs (`README*`, `CHANGELOG*`) updated if user-facing behavior changed.
- [ ] Zero copyrighted game assemblies included.
- [ ] Zero sensitive trigger terms leaked in public code, docs, locales, or FOMOD manifests.
- [ ] Ran `packaging/scripts/verify-locales.ps1` and all checks passed.
