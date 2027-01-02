# MasteryCamo Roadmap

Work is organized into self-contained steps and milestones.

## Completed Milestones (v1.0.0)

### Core Architecture, Hooks & Shader Pipeline
- Audited SPT `4.1.6` hook surface via `Mono.Cecil` (`27` verified client `ModulePatch` classes checked by [Tests/CheckClientHooks.ps1](Tests/CheckClientHooks.ps1)).
- Built `MasteryCamo.Client` (`.NET Framework 4.7.2`) and `MasteryCamo.Server` (`.NET 10.0`) with strict per-instance material isolation, stash icon hashing, reload/pool lifecycle safety, server-backed per-profile persistence, and insurance mail ID remapping.
- Built Unity `2022.3.43f1` Deferred Gamma `StandardSpecular` uber-shader (`MasteryUberCamo.shader`) loaded via `AssetBundle.LoadFromMemory` for live hot-reload.

### Mastery Camos, Procedural Packs & Progression
- **Gold & Platinum (Mode 7):** Forged 24k gold metallic finish (`gold_mastery` with dedicated thumbnail) and forged platinum relief (`platinum_mw4` replacing legacy `platinum_mastery`), using optimized `2048x2048` relief textures.
- **Damascus MW19 (Mode 3) & Harmonic Breach (Mode 5):** Complete built-in Mastery lineup with procedural seamless texture generators under `Tools/`.
- **Dark Matter BO6 & Solar Nova (Mode 8):** Chaotic curl-advected L1 vortices, luminance-preserving nebula tint mask, flowing stars, reactive metallic glitters with dual-tier halos, dual-phase flowing baked L2 obsidian relief (`dark_matter_obsidian_l2.png`), plus `UseCustomPalette` and reactive L2 crevice embers powering `Solar Nova`.
- **BotPack & Tiered Bot Spawns:** 34 seamless procedural textures across 10 pattern families (`digital`, `dragon`, `flora`, `hex`, `reptile`, `splinter`, `spray`, `stripes`, `tiger`, `topo`) driving 12 configurable tiers + `WildSpawnType` `RoleOverrides` in `bot_tiers.json`, ephemeral raid storage, and extraction promotion.
- **Native Mastery Achievements & Quest Unlocks:** 4 localized EN/RU achievements (`Gold`, `Platinum`, `Damascus`, `Dark Matter`) with retroactive stat sync, plus 2 endgame in-game quest unlocks (`Harmonic Breach`, `Solar Nova`).

### Preview UI, Stickers & Release Polish
- **Dual-Panel Preview & Stickers:** 8 shader-projected weapon stickers with mirroring and rest-pose stability, `Parts` tab with 3D hover highlight/picking and `Shift+LMB` global template rules, EN/RU localization, and mode-aware live Preset Editor.
- **v1.0.0 Polish:** Gated debug capture/dump buttons under `Debug -> EnablePresetEditor`, removed `StudioLight` / `PreviewLightingRig`, hid `Polyatomic` until reworked, switched `ThumbnailCache` to source-filename-hashed keys to eliminate stale icons, cleaned `dist/` packaging with `build.ps1 -Package` (flat `.7z` / `.zip` archive), downscaled `platinum_mw4_secondary.png` to `2048x2048`, and added [docs/ADDING_CAMOS.md](docs/ADDING_CAMOS.md).

## Completed Milestones (v1.1.0+)

### Modular Shader SDK, Addon Packs & Scrolling Camos
- **Modular Custom Shader SDK & Addons:** Added `MasteryCamoCommon.cginc` and `MasteryCamoAddonTemplate.shader`, self-contained `BepInEx/plugins/MasteryCamo/addons/<AddonName>/` discovery (bundles, presets, textures, stickers), JSON `CustomShader` bindings, and automatic live Editor sliders/color pickers for custom shader properties.
- **Scrolling Texture Shader & `Cat-Girl Smile`:** Added `MasteryScrollingCamo.shader` (`MasteryCamo/ScrollingTexture`) with native Z-up weapon-space triplanar scrolling, tilt angle, saturation/brightness tuning, and calibrated self-lit emission, plus the built-in `Cat-Girl Smile` preset (`Event` category, unlocked by default).
- **Per-Camo (`Ctrl+LMB`) & 5-Layer Category Rules:** Upgraded both the **Parts** tab and left-panel attachment categories (`Optics`, `Muzzle`, `Magazine`, `Tactical`, `Foregrip`) to `Auto / L1 / L2 / L3 / Stock` buttons supporting **LMB** (this weapon), **Ctrl+LMB** (this camo), and **Shift+LMB** (all camos) with module-first precedence, server-persisted `CategoryOverrides` (backward-compatible with legacy `Paint*` booleans), and stash icon hash support.

## Completed Milestones (v1.2.0 - In Progress)

### Sequential Per-Class Mastery Progression
- **Per-Class Progression Engine (`ProgressionStore`):** Configurable via `BepInEx/config/MasteryCamo/progression.json` (see [docs/PROGRESSION.md](docs/PROGRESSION.md)), persisted monotonically per profile on the server (`/masterycamo/progression` + `/masterycamo/progression/save`) with automatic native achievement granting via `SaveServer`.
- **Variant B Defaults:** Strict sequential tracking across 8 core weapon classes + optional `grenadeLauncher` (`Gold`: 60 kills / 20 HS -> `Platinum`: 100 kills / 30 PMCs / 3 bosses -> `Damascus`: 6 Platinum classes + 150 HS -> `Dark Matter`: 150 PMCs / 20 bosses), in-raid `NotificationManager` toast popups, live **Reload** support, and `Global` fallback mode for legacy profiles.
- **Gold Tuning & `Cat-Girl Smile` Quest Gate:** Baked warmer `gold_mastery` metal values (`#EAA212`, Fresnel `#FFC933`, `StudioReflection: 0.46`) to prevent raid washout, and locked `cat_girl_smile` behind a level 27 in-game trader quest (`5b47891f86f7744d1b23c571`).

## Completed Milestones (v2.0.0 - SPT 5.0 Port)

### SPT 5.0.0 Port (Unity `6000.5.7f1` / IL2CPP)
- Ported client plugin to `.NET 10.0` / IL2CPP (`BepInXDX` + `SPTushonka` `ModulePatch`, `27/27` hooks verified, `System.Text.Json`), replaced stripped Unity 6 APIs (CPU thumbnail resampling, `sharedMesh.bounds`, synthetic 3-point Studio preview rig), and updated server metadata (`~5.0.0`) and `int?` achievement counters.
- Rebuilt `masterycamo_shaders.bundle` in Unity `6000.5.7f1` with `_MasteryStencilType` (`WriteMask 3`) across all 10 camo shaders and live-toggleable `General -> AllowWinterSnowOnWeapons` (default `false`).
- Added `TODSkyProvider` (`Sky_Rs`) raid lighting support with `ambientEquatorColor` fallback and direct `renderer.sharedMaterials` clone updates for live reactivity and snow toggles.

## Completed Milestones (v2.1.0)

### Printed 3D Shader & 12 New Camos
- Added modular `MasteryCamo/Printed3D` shader (packed albedo/normal/gloss map with matte/satin dielectric response) powering `Printed`, `Disperse`, and `Black Topo`, plus 9 new seamless texture finishes (`Bubblegum Ops`, `Sunset Tropic`, `Frosted`, `Sticker Shock`, `Oni`, `Fire Topo`, `Hot Rod`, `Urban Flamingo`, `Currents`), with `1024x1024` textures for `Black Topo`, `Frosted`, `Sticker Shock`, `Fire Topo`, and `Sunset Tropic`.

### Arch Wrap & Recess Projection Fixes
- Decoupled arch height from module Z-extents, separated stocks, barrels, muzzle devices, and pistol grips onto independent arch bounds, and added tangent-grazing planar fallback in `MasteryCamoCommon.cginc` and `MasteryPrintedCamo.shader` to eliminate texture stretching on tall upper receivers and recessed rail cutouts.

### Bot Tier Schema & Boss Role Overrides
- Fixed `BotTierConfigFile.SchemaVersion` default (schema `3`) so default boss/guard/elite `RoleOverrides` initialize properly on fresh installs instead of assigning random mastery camos to bosses, classified newly added game client boss/guard/elite roles, and assigned `Printed` to a new boss role.

## Completed Milestones (v2.1.1)

### Sequential Progression PMC vs Boss Tracking & Auto-Migration
- Replaced the game's internal boss flag check in `ProgressionStore.RecordKill` with explicit `BotCamoDistributor.IsBossRole` and `IsPmcVictim` role checks so AI PMC kills no longer count as boss kills.
- Added a one-time `SchemaVersion 1 -> 2` progression migration that recalculates legacy counters where `PmcKills == 0` and `BossKills > 0` using the profile's PMC/boss kill ratio from `OverallCounters`, and updated `CamoAssignmentService.TrySetProgression` on the server to accept migrated `v2` snapshots without reverting them via `MergeMax`.

### Right-Click Favorite Camos
- Added `FavoriteCamoStore` persisted in `BepInEx/config/MasteryCamo/favorites.json` (reloaded with **Reload**).
- Right-clicking (`RMB`) any camo tile (including locked camos) toggles favorite status, pins favorites to the top of **All** and each category tab, and draws a thin yellow border when not currently selected.

### Printed Category Move
- Moved `Printed` (`printed_3d`) from `Special` to `Event` and bumped `CurrentPresetSchemaVersion` to `112`.

## Completed Milestones (v2.2.0)

### Native Challenges Sub-Tab (Tasks Screen)
- Added a native uGUI `Challenges` sub-tab next to operational tasks (available both in stash and in raid) with Global Mastery cards (Damascus Platinum-class counter and Dark Matter), aligned per-class Gold and Platinum progress bars, other unlockable camos and stickers with live quest status, and `All` / `In Progress` / `Unlocked` filters (gold-unlocked classes remain visible under `Unlocked`).
- Rebuilt `TasksScreen.ShowCurrentTab` guarding so vanilla sub-tab click handlers remain bound after closing and reopening Tasks on `Challenges`, and fixed `ScrollRect` / `Viewport` layout and uniform vertical column dividers.

### Camo Filter (`HiddenCamos` & `HideAnimeCamos`)
- Added F12 `CamoFilter` settings to hide specific camo preset IDs from the preview UI, Challenges tab, and AI spawns without breaking existing painted weapons, plus a two-way synced `HideAnimeCamos` preset toggle (`cat_girl_smile`).

## Planned Milestones

### Quest Localization Re-check (Optional)
- Confirm localized `Hint`/`HintRu` strings for quest-gated presets (`cat_girl_smile`: `5b47891f86f7744d1b23c571`, `harmonic_breach`: `59ca2eb686f77445a80ed049`, `solar_nova`: `5c51aac186f77432ea65c552`) match the SPT 5.0 database.

### Additional Mastery Camos
- Additional community-requested Mastery finishes.

### Tracer & Muzzle Flash Customization
- Per-weapon colored ballistic tracers and muzzle flash overrides integrated with the preview UI and server persistence.

### Animated GIF Stickers & Camos (Optional)
- Pure-C# GIF89a decoder swapping frame textures in `Update()` on existing shader uniforms without material rebuilds.
