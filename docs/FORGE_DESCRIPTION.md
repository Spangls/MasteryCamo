# MasteryCamo

![MasteryCamo](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/cover.png)

A Call of Duty-inspired weapon camouflage, animated Mastery finish, projected sticker, and achievement progression mod for **SPT 5.0** (`~5.0.0`).

> **Note (AI-Assisted Development):** This mod was developed with the assistance of AI tools. Back up your SPT profile before installing or upgrading, and avoid applying another weapon-camo mod to the same weapon simultaneously.

## Showcase

### In-Game Preview
![In-Game Preview](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/01_preview.webp)

### Camos, Scale & Offsets
![Camos, Scale & Offsets](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/02_camos_and_scale.webp)

### Per-Module Parts Editor
![Per-Module Parts Editor](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/03_parts_editor.webp)

### Killstreak Reactivity
![Killstreak Reactivity](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/04_reactivity.webp)

### Projected 3D Weapon Stickers
![Projected 3D Weapon Stickers](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/05_stickers.webp)

### Hideout Reload & Persistence
![Hideout Reload & Persistence](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/06_hideout_reload.webp)

### Challenges Progress Tab
![Challenges Progress Tab](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/10_challenges_tab.jpg)

## Features

- **3-Layer Weapon Camo System (`L1` / `L2` / `L3`):** Separates primary receiver/handguard/stock finishes, secondary grips/mags/attachments/buffer tubes, and hardware accents while preserving original surface wear, engravings, and normal/specular details.
- **Built-in Camo Lineup:**
  - **Mastery:** `Gold`, `Platinum`, `Damascus (MW19)`, `Dark Matter (BO6)`, `Dark Matter (Custom)`, `Pearl`, `Interstellar`, `Zircon Scale`, `Harmonic Breach`, `Solar Nova (Custom)`, and more.
  - **Event:** `Cat-Girl Smile` (animated diagonally scrolling wrap over uniform semi-matte black polymer attachments), `Printed` (custom 3D-printed layer-line/normal/gloss shader).
  - **Special & Topo (11 New Finishes):** `Bubblegum Ops`, `Sunset Tropic`, `Frosted`, `Sticker Shock`, `Oni`, `Fire Topo`, `Hot Rod`, `Disperse`, `Urban Flamingo`, `Currents`, and `Black Topo`.
  - **BotPack (34 Seamless Procedural Textures):** 10 pattern families (`digital`, `dragon`, `flora`, `hex`, `reptile`, `splinter`, `spray`, `stripes`, `tiger`, `topo`).
  - **Tactical & Solid:** `Tactical Two-Tone`, `Matte Black`.
- **Modular Shaders & Addon Packs:** Drop-in self-contained `addons/<AddonName>/` support for community camos, custom shaders (built on `MasteryCamoCommon.cginc`, including built-in `MasteryCamo/DarkMatterBO6`, `MasteryCamo/DarkMatterCustom`, `MasteryCamo/HarmonicBreach`, `MasteryCamo/PlatinumRelief`, `MasteryCamo/AnisotropicMetal`, `MasteryCamo/ScrollingTexture`, `MasteryCamo/ReliefMetallic`, `MasteryCamo/Printed3D`, and `MasteryCamo/CosmicFlow`), and stickers, hot-reloadable in-game.
- **Live 3D Preview & Parts Editor:** Right-click any weapon -> **MASTERY CAMO** to tweak scale, 90° rotation, X/Y offsets, preview lighting (**Stock** / **Studio**, default **Studio**), right-click (`RMB`) any camo tile (including locked ones) to pin favorites to the top of **All** and category tabs with a thin yellow border, use 5-layer attachment category buttons (`Auto`, `L1`, `L2`, `L3`, `Stock` for Optics, Muzzles, Magazines, Tactical, Foregrips), or override individual modules with 3D hover highlight & click-on-weapon picking (**LMB** = this weapon, **Ctrl+LMB** = this camo across all weapons, **Shift+LMB** = global across all camos; module rules override category rules).
- **Killstreak Reactivity:** Animated Mastery camos dynamically ramp up glow, sparkles, halos, and L2 crevice embers as you score kills in raid (preview slider included).
- **Winter Snow Toggle (`AllowWinterSnowOnWeapons`):** Excludes painted weapons from winter screen-space snow cover by default (`false`) to match uncamoed weapons; toggle it on live in the F12 menu without re-equipping or restarting.
- **8 Projected 3D Weapon Stickers:** Click and drag directly on the weapon model with scale, rotation, opacity, nudge, opposite-side mirroring, and custom `.png` sticker support (`textures/stickers/custom/`).
- **Sequential Per-Class Mastery Progression & Native Achievements:**
  - Configurable via `BepInEx/config/MasteryCamo/progression.json` (hot-reloadable via **Reload**).
  - Defaults to **`Sequential`** mode across 8 weapon classes (+ optional Grenade Launchers as bonus):
    - *Gold* (per class): `60` kills & `20` headshots
    - *Platinum* (per class, after Gold): `100` kills, `30` PMCs & `3` bosses
    - *Damascus* (all weapons, after 6 Platinum classes): `150` headshots
    - *Dark Matter* (all weapons, after Damascus): `150` PMCs & `20` bosses
  - Grants native in-game Mastery achievements on first unlock per tier, supports legacy `Global` mode and `KeepLegacyAchievementUnlocks` for existing profiles, plus quest-gated unlocks tied to endgame in-game quests.
- **In-Game Challenges Progress Tab:** Adds a native **Challenges** sub-tab inside the in-game Tasks screen (works in stash and in raid) with Global Mastery cards (**Damascus** Platinum-class counter and **Dark Matter**), per-class **Gold** and **Platinum** progress bars, other unlockable camos and stickers, and **All** / **In Progress** / **Unlocked** filters.
- **Camo Filter (`HideAnimeCamos` & `HiddenCamos`):** Hide specific camo preset IDs (or flip the quick `HideAnimeCamos` preset toggle) from the preview UI, Challenges tab, and AI spawns via the F12 menu.
- **Server-Backed Persistence & Insurance Returns:** Saved per profile in `SPT_Runtime/user/MasteryCamo/<profileId>.json` across raids, stash icons, and insurance returns.
- **Tiered AI Bot & Boss Camo Spawns:** 12 configurable AI tiers (regular AI, 8 level-bracketed PMC tiers, elite AI, guards, and bosses) + per-`WildSpawnType` `RoleOverrides` in `BepInEx/config/MasteryCamo/bot_tiers.json`. Unlooted bot guns stay ephemeral in memory; extracting alive promotes looted camo weapons permanently.
- **Optional Live Preset Editor (`EnablePresetEditor`):** Mode-aware FX controls, HSV color wheel popup, optional tooltips, and debug capture/dump tools.
- **Full EN / RU Localization:** Automatically follows the game client language (overridable via F12 `General -> Language`), with localized EN/RU achievements.

## Compatibility

- **SPT:** `~5.0.0` (Unity `6000.5.7f1`, IL2CPP / BepInXDX + SPTushonka).
- **All Vanilla & Modded Weapons:** Works universally with weapons and attachments added by any weapon mod (runtime material patching with weapon-space triplanar projection; no hardcoded weapon ID lists or vanilla `.bundle` edits). Translucent polymer magazines (e.g. stock 30-round MPX mag) intentionally keep their see-through body unpainted so rounds stay visible; only opaque parts receive camo and stickers.
- **Graphics & FX Mods:** Tested with **Amands's Graphics** (`AmandsGraphics`) and **HollywoodFX** (`HollywoodFX` / `HollywoodGraphics`).
- **Other Camo Mods:** Avoid applying another weapon-camo mod that overrides `Renderer.sharedMaterials` or `WeaponPreview` to the same weapon at the same time.

## Installation

1. Download the latest `MasteryCamo-*.7z` archive from the release link.
2. Extract with **7-Zip** directly into your SPT root folder (containing `BepInEx/` and `SPT_Runtime/`) so it merges:
   - `BepInEx/plugins/MasteryCamo/`
   - `SPT_Runtime/user/mods/MasteryCamo/`
3. Launch the SPT server and client.

Your saved weapons, global module rules (`template_layers.json`), progression settings (`progression.json`), bot tier config (`bot_tiers.json`), and editor overrides (`camos/overrides/`) live outside the core mod binaries and persist across updates.

## Configuration (BepInEx F12 Menu)

- **General:** `Language` (`Auto` / `English` / `Russian`), `AllowWinterSnowOnWeapons` (`false` default, live-toggleable)
- **CamoFilter:** `HideAnimeCamos` (`false`), `HiddenCamos` (comma-separated preset IDs to hide from UI, Challenges, and bot spawns)
- **Preview:** `HighlightColor`, `LightingMode` (`Studio` default / `Stock`)
- **Progression:** `UnlockAll` (`false` default)
- **Reactivity:** `EnableKillstreakReactivity` (`true`), `KillsForMaxReactivity` (`12`), `MaxReactiveLevel` (`2.0`)
- **BotCamos:** `EnableBotCamos` (`true`), `PersistLootedBotCamos` (`true`), per-tier spawn chances across all 12 AI tiers (`5%` basic AI, `12%` PMC tiers 1-8, `25%` elite/guards, `75%` bosses)
- **Debug:** `EnablePresetEditor` (`false`), `ShowEditorTooltips` (`false`), `CaptureScreenshotKey` (`F10`)

## Links & Custom Camos

- **Source Code (MIT License):** https://github.com/Spangls/MasteryCamo
- **Guide to Adding Custom Camos (Textures, JSON Presets & Shaders):** https://github.com/Spangls/MasteryCamo/blob/main/docs/ADDING_CAMOS.md
- **Mastery Progression Guide (`progression.json`):** https://github.com/Spangls/MasteryCamo/blob/main/docs/PROGRESSION.md
- **Architecture & Developer/Agent Guide:** https://github.com/Spangls/MasteryCamo/blob/main/ARCHITECTURE.md
