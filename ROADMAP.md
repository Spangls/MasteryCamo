# MasteryCamo Roadmap

Work is organized into self-contained steps and milestones.

## Completed Milestones (v0.1.0)

### Step 0: Project Context & Architecture
- Audited EFT `0.16.9.40743` / SPT `4.1.6` hook surface via `Mono.Cecil` and created [AGENTS.md](AGENTS.md), [ARCHITECTURE.md](ARCHITECTURE.md), and [ROADMAP.md](ROADMAP.md).

### Step 1: Plugin Skeleton, Context Menu & 3D Preview UI
- Created `MasteryCamo.Client` (`.NET Framework 4.7.2`) with `MASTERY CAMO` weapon context menu entry, `WeaponModdingScreen` / `WeaponPreview` hook reuse, category filters, and JSON preset loading (`camos/*.json`).

### Step 2: Weapon/Mod Material Lifecycle, Reload Hook & Texture Dumper
- Implemented `ObjectsFactory`, `Firearms.SetupMod`/`RemoveMod`, `AssetPoolObject`, `CloneItemInternal`, `HotObject`, and `RainCondensator` lifecycle hooks with strict per-instance material isolation and `_MainTex` UV dumper.

### Step 3: Unity `2022.3.43f1` Shader Bundle
- Built `Unity/` batch pipeline (`build_shader.ps1`) producing Deferred-compatible `MasteryUberCamo.shader` (`Assets/Bundles/masterycamo_shaders.bundle`).

### Step 4: Shader Integration & Core Mastery Presets
- Added animated `Dark Matter`, `Solar Nova`, `Gold`, `Platinum`, `Polyatomic`, `Tactical Two-Tone`, and `Matte Black` presets, plus `Damascus (MW19)` and `Harmonic Breach` with procedural texture generators under `Tools/`.

### Step 5: Stash Icons, Category Toggles & Texture Controls
- Added `IconsHash` / `ShaderReplacer` stash thumbnail updates, per-category toggles (`Optics`, `Muzzles`, `Magazines`, `Tactical`, `Foregrips`), pattern scale, 90-degree rotation, X/Y offset sliders, and on-disk thumbnail caching.

### Step 6 & 6.1: Shader-Projected Stickers
- Added 8 weapon-local projected sticker slots with click-and-drag placement, scale/rotation/opacity/nudge controls, double-sided mirroring, rest-pose matrix stability during reloads/`Patrol`, custom folder live reload, and optional unlockable preset manifest support.

### Step 7: Killstreak Reactivity, Native Server Persistence & Achievements
- Added `KillstreakTracker` driving `_ReactiveLevel` in raids.
- Built `MasteryCamo.Server` (`.NET 10.0`) registering 5 Mastery achievements (`Gold`, `Platinum`, `Polyatomic`, `Dark Matter`, `Solar Nova`) with retroactive stat sync and EN/RU achievement locales.
- Added server-backed per-profile assignment persistence (`SPT_Runtime/user/MasteryCamo/<profileId>.json`) and insurance mail ID remapping (`MailInsuranceRemapPatch`).

### Release Polish (Pre-Public v0.1.0)
- **EN/RU Client Localization:** Dynamic `UiLocale` auto-following `EFT.LocalizationManager` with F12 override (`General -> Language`).
- **Dual-Panel Preview & Studio Lighting:** Split controls into a top-left panel + tall right workspace, added isolated 4-point `PreviewLightingRig` (`Preview -> StudioLight`), and moved preset editor color controls into a floating HSV color wheel popup.
- **Selective Per-Module & Global Layer Overrides:** Added `Parts` tab (`Auto / L1 / L2 / L3 / Stock`), 3D mesh + `GL.LINES` boundary highlight (`Preview -> HighlightColor`), click-on-weapon cursor picking, auto L2 classification for buffer tubes/buttpads, and `Shift+LMB` global template rules (`BepInEx/config/MasteryCamo/template_layers.json`).
- **Open-Source Repo Cleanup:** Parameterized `$(SptRoot)` / script paths, removed third-party sample textures/stickers, and added MIT [LICENSE](LICENSE) and [README.md](README.md).

## Planned Milestones

### Tracer & Muzzle Flash Customization (Next)
- Per-weapon colored ballistic tracers and muzzle flash overrides integrated with the preview UI and server persistence.

### Bot & Boss Camo Spawns (Optional)
- Client-side tiered camo pools for scavs, PMCs by level bracket, raiders, and signature boss loadouts (`WildSpawnType`), promoting looted trophy guns cleanly on extraction.

### Animated GIF Stickers & Camos (Optional)
- Pure-C# GIF89a decoder swapping frame textures in `Update()` on existing shader uniforms without material rebuilds.
