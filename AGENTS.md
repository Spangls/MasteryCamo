# Agent Guide: MasteryCamo

Canonical guide for developers and coding agents working on `MasteryCamo` in the repository root (`.`).

## Environment & Build Paths

- **EFT Client:** `0.16.9.40743` (`<SPT>\EscapeFromTarkov.exe`)
- **Unity Version:** `2022.3.43f1` (`<SPT>\UnityPlayer.dll`, Built-in Render Pipeline / Deferred)
- **SPT Server:** `4.1.6-RELEASE` (`<SPT>\SPT_Runtime\SPT.Server.dll`)
- **Target Frameworks:** Client plugin `.NET Framework 4.7.2`, Server mod `.NET 10.0`
- **SPT Root Resolution (`$(SptRoot)`):** Configured in [Directory.Build.props](Directory.Build.props) via `-p:SptRoot=...` (or `build.ps1 -SptRoot ...`), `SPT_DIR` env var, relative `..\..` fallback when checked out inside `<SPT>\_src\MasteryCamo`, or an optional gitignored `Directory.Build.user.props`.
- **Reference Assemblies (`$(SptRoot)`):**
  - EFT & Unity: `<SPT>\EscapeFromTarkov_Data\Managed\` (`Assembly-CSharp.dll`, `UnityEngine*.dll`, `ItemComponent.Types.dll`, `Comfort.dll`, `Newtonsoft.Json.dll`, etc.)
  - BepInEx & Harmony: `<SPT>\BepInEx\core\` (`BepInEx.dll`, `0Harmony.dll`, `Mono.Cecil.dll`)
  - SPT Client: `<SPT>\BepInEx\plugins\spt\` (`spt-core.dll`, `spt-common.dll`, `spt-reflection.dll`)
  - SPT Server: `<SPT>\SPT_Runtime\` (`SPTarkov.Server.Core.dll`, `SPTarkov.DI.dll`, `SPTarkov.Common.dll`, `SemanticVersioning.dll`, `0Harmony.dll`)

## Working Rules

- Keep all source files, docs, Unity shader sources, and build scripts inside this repository.
- Do NOT deploy DLLs or AssetBundles into `<SPT>\BepInEx\plugins\`, modify `<SPT>\SPT_Runtime\`, or touch live user profiles/configs without explicit user approval.
- Do NOT mutate EFT assemblies or existing third-party plugins. Use `Mono.Cecil` read-only inspection against `<SPT>\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll` to verify exact method names and signatures before writing Harmony patches (and keep [Tests/CheckClientHooks.ps1](Tests/CheckClientHooks.ps1) updated).
- **Runtime Compatibility Note:** Avoid applying two weapon-camo mods that override `Renderer.sharedMaterials` or `WeaponPreview` to the same weapon simultaneously.
- Work incrementally following [ROADMAP.md](ROADMAP.md) and keep [ARCHITECTURE.md](ARCHITECTURE.md) and [ROADMAP.md](ROADMAP.md) aligned with implemented behavior.
