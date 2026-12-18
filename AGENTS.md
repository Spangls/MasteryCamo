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

## Engineering Notes & Pitfalls

### Shader & Preview Lighting (`MasteryUberCamo.shader`)
- **Gamma Color Space:** EFT `0.16.9` runs in Gamma space (`m_ActiveColorSpace: 0`, `lightsUseLinearIntensity=False`, Deferred rendering). Keep `Unity/ProjectSettings/ProjectSettings.asset` at `m_ActiveColorSpace: 0` (Linear `1` washes out dark finishes).
- **Dark Matte Specular & Lighting:** Keep `StandardSpecular` with smoothness-scaled dielectric `F0` suppression so dark matte layers stay black. Avoid fake ambient shader emission or bright directional/spot preview lights (they bleach matte surfaces); `PreviewLightingRig` uses a 6-lamp close-range `Point` ring (`StudioLight` defaults to `0.0`).
- **Mode 6 (Gloss/Matte):** Expects full-range `#000000..#FFFFFF` B&W masks (not low-contrast dark grey on black).
- **Hot-Reloadable Shader & Textures:** `CamoShaderProvider` loads the `.bundle` via `AssetBundle.LoadFromMemory`, so updated `.bundle` and `.png` files reload live in-game via the Camo UI `Reload` button without restarting EFT.

### Procedural Textures & Presets (`Tools/`, `Client/CamoCatalog.cs`)
- Generate procedural camos at `2048x2048` with `2x2` SSAA and periodic 4D `TorusFbm` for seamless wrapping; verify `maxWrapDelta` vs `maxInteriorDelta` and visually inspect generated PNGs.
- For flowing Damascus/topographic stripes without bullseye ovals or large blobs/voids, combine an integer-periodic directional ramp (`kU * u + kV * v`) with bounded smooth `TorusFbm` warp/waves rather than pure 2D noise contours.
- `CamoLayerConfig.TextureStrength` (`0..1`) blends a layer's PNG toward its `ColorHex`; PNG alpha still exposes the stock weapon finish underneath.
- Live editor saves go to `<SPT>/BepInEx/plugins/MasteryCamo/camos/*.json`; when porting tuned presets into `Client/CamoCatalog.cs`, bump `CurrentPresetSchemaVersion` so existing installs upgrade cleanly.

### EFT / SPT Hook & Lifecycle Gotchas
- Initial-wave bots spawn via `Player.Init` **before** `GameWorld.OnGameStarted()`. Never clear ephemeral bot camos in `GameWorld.OnGameStarted()`; clear them only in `GameWorld.Dispose()`.
- `BaseLocalGame<T>.CG_GameEnd` calls `Player.OnGameSessionEnd(ExitStatus, ...)` before `CleanUp()` disposes players and `GameWorld.Dispose()`; promote extracted bot weapons in `Player.OnGameSessionEnd` on `Survived` / `Runner` / `Transit`.
- Synchronous `ObjectsFactory.CreateItem` overloads delegate to `CreateItemAsync`, so patching `CreateItemAsync` covers world models, FPS hands, inspect previews, and icons.
- `EFT.GameWorld.MainPlayer` is a field (`Assert-Field` in `CheckClientHooks.ps1`), and `using EFT;` shadows `BepInEx.Paths` (always write `BepInEx.Paths.ConfigPath`).

### Build Notes
- `build.ps1` compiles Client + Server, runs `Tests/CheckClientHooks.ps1` (`27` `ModulePatch` classes), and stages `dist/`.
- `build_shader.ps1` runs Unity `2022.3.43f1` headless; close Unity Editor first and ensure `Unity/Temp/UnityLockfile` is absent. Unity's `LicensingClient` needs unrestricted local IPC access outside strict sandboxes.
