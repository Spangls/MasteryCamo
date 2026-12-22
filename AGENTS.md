# Agent Guide: MasteryCamo

Canonical guide for developers and AI coding agents working on `MasteryCamo` in the repository root (`.`).

## Environment & Build Paths

- **EFT Client:** `0.16.9.40743` (`<SPT>\EscapeFromTarkov.exe`)
- **Unity Version:** `2022.3.43f1` (`<SPT>\UnityPlayer.dll`, Built-in Render Pipeline / Deferred, Gamma space)
- **SPT Server:** `4.1.6-RELEASE` (`<SPT>\SPT_Runtime\SPT.Server.dll`)
- **Target Frameworks:** Client plugin `.NET Framework 4.7.2`, Server mod `.NET 10.0`
- **SPT Root Resolution (`$(SptRoot)`):** Configured in [Directory.Build.props](Directory.Build.props) via `-p:SptRoot=...` (or `build.ps1 -SptRoot ...`), `SPT_DIR` env var, relative `..\..` fallback when checked out inside `<SPT>\_src\MasteryCamo`, or an optional gitignored `Directory.Build.user.props`.
- **Key Docs:** [README.md](README.md) (player overview), [ARCHITECTURE.md](ARCHITECTURE.md) (system design & hook surface), [docs/ADDING_CAMOS.md](docs/ADDING_CAMOS.md) (3-tier camo authoring guide), [ROADMAP.md](ROADMAP.md) (milestones).

## Repository Map

- `Client/` — BepInEx plugin (`MasteryCamo.Client.dll`), Harmony patches (`27` `ModulePatch` classes), IMGUI preview/editor, catalogs, `ThumbnailCache`, `BotCamoDistributor`, `KillstreakTracker`.
- `Server/` — SPT `4.1.x` server mod (`MasteryCamo.Server.dll`), per-profile assignment storage, achievement definitions/locales (`db/`), insurance ID remapping.
- `Unity/Assets/MasteryCamo/Shaders/MasteryUberCamo.shader` — Legacy Uber-shader supporting Modes `0..8` (keep untouched so Unity caches it).
- `Unity/Assets/MasteryCamo/Shaders/MasteryCamoCommon.cginc` — Shared include for modular custom camo shaders (weapon-space triplanar, L1/L2/L3, reflections, 8 stickers).
- `Unity/Assets/MasteryCamo/Shaders/MasteryCamoAddonTemplate.shader` — Minimal SDK template for standalone/addon shaders.
- `Unity/Assets/MasteryCamo/Shaders/MasteryScrollingCamo.shader` — Built-in modular scrolling wrap shader (`MasteryCamo/ScrollingTexture`, EFT Z-up triplanar mapping).
- `Assets/Bundles/masterycamo_shaders.bundle` — Prebuilt Unity `2022.3.43f1` AssetBundle loaded via `LoadFromMemory` (auto-packs all `Shaders/*.shader`).
- `Assets/SampleCamos/` — Built-in camo textures, thumbnails, and the 34-texture `BotPack/`.
- `Tools/` — Procedural PowerShell + C# texture/thumbnail generators (`Generate-*.ps1`) and QA helpers (`compare_camo.ps1`).
- `Tests/CheckClientHooks.ps1` — Static `Mono.Cecil` verifier for all EFT `0.16.9` hook targets.

## Working Rules

- Keep all source files, docs, Unity shader sources, and build scripts inside this repository.
- Do NOT deploy DLLs or AssetBundles into `<SPT>\BepInEx\plugins\`, modify `<SPT>\SPT_Runtime\`, or touch live user profiles/configs without explicit user approval.
- Do NOT mutate EFT assemblies or existing third-party plugins. Use `Mono.Cecil` read-only inspection against `<SPT>\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll` to verify exact method names and signatures before writing Harmony patches (and keep [Tests/CheckClientHooks.ps1](Tests/CheckClientHooks.ps1) updated).
- **Runtime Compatibility:** Avoid applying two weapon-camo mods that override `Renderer.sharedMaterials` or `WeaponPreview` to the same weapon simultaneously.
- Preserve existing built-in camo visuals (especially `dark_matter` Mode 8 default behavior) when adding new uniforms or modes; gate new features behind explicit preset flags or zero-default floats.

## Engineering Notes & Pitfalls

### Shader & Lighting (`MasteryUberCamo.shader`)
- **Gamma Color Space:** Keep `Unity/ProjectSettings/ProjectSettings.asset` at `m_ActiveColorSpace: 0` (Linear `1` washes out dark finishes in EFT).
- **Dark Matte Specular:** Keep `StandardSpecular` with smoothness-scaled dielectric `F0` suppression so dark matte layers stay black.
- **Editor vs Menu / Raid Lighting:** EFT's Modding/Editor screen lacks the Main Menu / Raid tonemapping & bloom stack. Always verify final brightness/contrast in Menu or Raid, not only in the Editor. `_PreviewLift` lifts only the Editor; `_InRaid` calibrates Raid lighting.
- **Mode 6 (Gloss/Matte):** Expects full-range `#000000..#FFFFFF` B&W masks.
- **Mode 8 (DarkMatter BO6 / Custom Palette):** Default `UseCustomPalette = false` preserves the finalized Dark Matter BO6 ramp bit-for-bit. Set `UseCustomPalette = true` to drive L1 ramp, warm star tint, glitter core/body (`_GlitterCoreColor`, `_GlitterBodyColor`), halos, and warm L2 relief/reactive crevice embers (`_L2EmberStrength`, `_L2EmberColor`) purely from preset JSON (e.g. `solar_nova`).
- **Hot-Reloadable Bundle & Textures:** `CamoShaderProvider` loads the `.bundle` via `AssetBundle.LoadFromMemory`, so updated `.bundle` and `.png` files reload live via the UI **Reload** button without restarting EFT.

### Textures, Presets & Caching (`Tools/`, `Client/CamoCatalog.cs`, `Client/ThumbnailCache.cs`)
- Generate procedural camos at `1024–2048` with `2x2` SSAA and periodic 4D `TorusFbm` for seamless wrapping; verify `maxWrapDelta` vs `maxInteriorDelta` and visually inspect generated PNGs.
- For flowing Damascus/topographic stripes without bullseye ovals, combine an integer-periodic directional ramp (`kU * u + kV * v`) with bounded smooth `TorusFbm` warp/waves rather than pure 2D noise contours.
- `ThumbnailCache` keys `.mcthumb` filenames by `presetId` + FNV-1a hash of the source filename (`MakeSafeCacheFileName(id, sourcePath)`), automatically invalidating stale caches when a preset's `ThumbnailPath` or `Layer1.TexturePath` changes.
- Live editor saves for built-in presets go to `BepInEx/plugins/MasteryCamo/camos/overrides/<id>.json`. When porting tuned values into `Client/CamoCatalog.cs`, bump `CurrentPresetSchemaVersion` so existing installs regenerate base `camos/*.json`.
- Debug UI buttons (`Dump (_MainTex)`, `Shot (F10)`, `3x Burst`) are gated behind `Debug -> EnablePresetEditor`.

### EFT / SPT Hook & Lifecycle Gotchas
- Initial-wave bots spawn via `Player.Init` **before** `GameWorld.OnGameStarted()`. Clear ephemeral bot camos only in `GameWorld.Dispose()`.
- `BaseLocalGame<T>.CG_GameEnd` calls `Player.OnGameSessionEnd(ExitStatus, ...)` before `CleanUp()` disposes players and `GameWorld.Dispose()`; promote extracted bot weapons in `Player.OnGameSessionEnd` on `Survived` / `Runner` / `Transit`.
- Synchronous `ObjectsFactory.CreateItem` overloads delegate to `CreateItemAsync`, so patching `CreateItemAsync` covers world models, FPS hands, inspect previews, and icons.
- `EFT.GameWorld.MainPlayer` is a field (`Assert-Field` in `CheckClientHooks.ps1`), and `using EFT;` shadows `BepInEx.Paths` (always write `BepInEx.Paths.ConfigPath`).

### Build & Packaging Commands
- **Build + Verify + Stage `dist/`:** `powershell -ExecutionPolicy Bypass -File build.ps1`
- **Clean Release Archive (`dist/MasteryCamo-1.1.0.7z`):** `powershell -ExecutionPolicy Bypass -File build.ps1 -Package` (flat root containing `BepInEx/` and `SPT_Runtime/`; prefers 7-Zip, falls back to `.zip`).
- **Fast Dev Iterate:** `dev_deploy.ps1 -Shader` / `dev_deploy.ps1 -Client -Deploy` (copies updated DLL, bundle, and `Assets/SampleCamos/*.png`).
- **Unity Shader Build:** `build_shader.ps1` requires **Unity `2022.3.43f1`** closed with no `Unity/Temp/UnityLockfile`. Unity's `LicensingClient` needs local IPC access outside strict sandboxes.
