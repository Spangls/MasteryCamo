# Agent Guide: MasteryCamo

Canonical guide for developers and coding agents working on `MasteryCamo` in the repository root (`.`).

## Environment & Verified Paths

- **EFT Client:** `0.16.9.40743` (`<SPT>\EscapeFromTarkov.exe`)
- **Unity Version:** `2022.3.43f1` (`<SPT>\UnityPlayer.dll` file version `2022.3.43.8735101`, Built-in Render Pipeline / Deferred)
- **SPT Server:** `4.1.6-RELEASE` (`<SPT>\SPT_Runtime\SPT.Server.dll`)
- **Target Framework (Client Plugin):** `.NET Framework 4.7.2`
- **Reference Assemblies (`$(SptRoot)`):**
  - EFT & Unity: `<SPT>\EscapeFromTarkov_Data\Managed\` (`Assembly-CSharp.dll`, `UnityEngine*.dll`, `ItemComponent.Types.dll`, `Comfort.dll`, `Newtonsoft.Json.dll`, etc.)
  - BepInEx & Harmony: `<SPT>\BepInEx\core\` (`BepInEx.dll`, `0Harmony.dll`, `Mono.Cecil.dll`)
  - SPT Client: `<SPT>\BepInEx\plugins\spt\` (`spt-core.dll`, `spt-common.dll`, `spt-reflection.dll`)
  - SPT Server: `<SPT>\SPT_Runtime\` (`SPTarkov.Server.Core.dll`, `SPTarkov.DI.dll`, `SPTarkov.Common.dll`, `SemanticVersioning.dll`, `0Harmony.dll`)

## Working Rules

- Keep all source files, docs, Unity shader sources, and build scripts inside this repository.
- Do NOT deploy DLLs or AssetBundles into `<SPT>\BepInEx\plugins\`, modify `<SPT>\SPT_Runtime\`, or touch live user profiles/configs without explicit user approval.
- Do NOT mutate EFT assemblies or existing third-party plugins. Use `Mono.Cecil` read-only inspection against `<SPT>\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll` to verify exact method names and signatures before writing Harmony patches.
- **Runtime Compatibility Note:** Other weapon camo/material plugins (e.g., `7Bpencil.WeaponCamoAndStickers`) also override weapon renderer materials and hook `WeaponPreview` / `WeaponModdingScreen` / `ItemUiContext`. When testing `MasteryCamo` in-game, avoid applying two camo mods to the same weapon simultaneously.
- Work incrementally following [ROADMAP.md](ROADMAP.md). Update [ARCHITECTURE.md](ARCHITECTURE.md) and [ROADMAP.md](ROADMAP.md) when verified API signatures or scope decisions change.
