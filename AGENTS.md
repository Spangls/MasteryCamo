# Agent Guide: MasteryCamo

Canonical guide for developers and coding agents working on `MasteryCamo` in `d:\SPT\_src\MasteryCamo`.

## Environment & Verified Paths

- **EFT Client:** `0.16.9.40743` (`D:\SPT\EscapeFromTarkov.exe`)
- **Unity Version:** `2022.3.43f1` (`D:\SPT\UnityPlayer.dll` file version `2022.3.43.8735101`, Built-in Render Pipeline / Deferred)
- **SPT Server:** `4.1.6-RELEASE` (`D:\SPT\SPT_Runtime\SPT.Server.dll`)
- **Target Framework (Client Plugin):** `.NET Framework 4.7.2`
- **Reference Assemblies:**
  - EFT & Unity: `D:\SPT\EscapeFromTarkov_Data\Managed\` (`Assembly-CSharp.dll`, `UnityEngine*.dll`, `ItemComponent.Types.dll`, `Comfort.dll`, `Newtonsoft.Json.dll`, etc.)
  - BepInEx & Harmony: `D:\SPT\BepInEx\core\` (`BepInEx.dll`, `0Harmony.dll`, `Mono.Cecil.dll`)
  - SPT Client: `D:\SPT\BepInEx\plugins\spt\` (`spt-core.dll`, `spt-common.dll`, `spt-reflection.dll`)
- **Local Reference Plugins (read-only inspection & local test textures only):**
  - `D:\SPT\BepInEx\plugins\7Bpencil.WeaponCamoAndStickers\` (`textures\camos`, `textures\stickers`, `7Bpencil.WeaponCamoAndStickers.dll`, `7Bpencil.MaterialEditor.dll`)
  - `D:\SPT\BepInEx\plugins\Hawks-M7-Prism\` (`Hawks.M7Prism.Client.dll`, `prism-inspect.bundle`)

## Working Rules

- Keep all source files, docs, Unity shader sources, and build scripts inside `d:\SPT\_src\MasteryCamo\`.
- Do NOT deploy DLLs or AssetBundles into `D:\SPT\BepInEx\plugins\`, modify `D:\SPT\SPT_Runtime\`, or touch live user profiles/configs without explicit user approval.
- Do NOT mutate EFT assemblies or existing third-party plugins. Use `Mono.Cecil` read-only inspection against `D:\SPT\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll` to verify exact method names and signatures before writing Harmony patches.
- **Runtime Conflict Warning:** `7Bpencil.WeaponCamoAndStickers` also overrides weapon renderer materials and hooks `WeaponPreview` / `WeaponModdingScreen` / `ItemUiContext`. When testing `MasteryCamo` in-game, either test on an unpainted weapon or temporarily disable `7Bpencil.WeaponCamoAndStickers`.
- Never commit, push, or alter unrelated directories in `d:\SPT\_src\`.
- Work incrementally following [ROADMAP.md](ROADMAP.md). Update [ARCHITECTURE.md](ARCHITECTURE.md) and [ROADMAP.md](ROADMAP.md) when verified API signatures or scope decisions change.
