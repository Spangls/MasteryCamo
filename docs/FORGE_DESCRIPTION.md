# MasteryCamo (`v1.1.0`)

![MasteryCamo](https://raw.githubusercontent.com/Spangls/MasteryCamo/main/docs/media/cover.png)

A Call of Duty-inspired weapon camouflage, animated Mastery finish, projected sticker, and achievement progression mod for **SPT 4.x** (`~4.1.6`).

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

## Features

- **3-Layer Weapon Camo System (`L1` / `L2` / `L3`):** Separates primary receiver/handguard/stock finishes, secondary grips/mags/attachments/buffer tubes, and hardware accents while preserving original EFT wear, engravings, and normal/specular details.
- **Built-in Camo Lineup:**
  - **Mastery:** `Gold`, `Platinum`, `Damascus (MW19)`, `Dark Matter`, `Harmonic Breach`, `Solar Nova`.
  - **Event (Unlocked by Default):** `Cat-Girl Smile` (animated diagonally scrolling wrap over uniform semi-matte black polymer attachments).
  - **BotPack (34 Seamless Procedural Textures):** 10 pattern families (`digital`, `dragon`, `flora`, `hex`, `reptile`, `splinter`, `spray`, `stripes`, `tiger`, `topo`).
  - **Tactical & Solid:** `Tactical Two-Tone`, `Matte Black`.
- **Modular Shaders & Addon Packs:** Drop-in self-contained `addons/<AddonName>/` support for community camos, custom shaders (built on `MasteryCamoCommon.cginc`, including built-in `MasteryCamo/ScrollingTexture`), and stickers, hot-reloadable in-game.
- **Live 3D Preview & Parts Editor:** Right-click any weapon -> **MASTERY CAMO** to tweak scale, 90° rotation, X/Y offsets, 5-layer attachment category buttons (`Auto`, `L1`, `L2`, `L3`, `Stock` for Optics, Muzzles, Magazines, Tactical, Foregrips), or override individual modules with 3D hover highlight & click-on-weapon picking (**LMB** = this weapon, **Ctrl+LMB** = this camo across all weapons, **Shift+LMB** = global across all camos; module rules override category rules).
- **Killstreak Reactivity:** Animated Mastery camos dynamically ramp up glow, sparkles, halos, and L2 crevice embers as you score kills in raid (preview slider included).
- **8 Projected 3D Weapon Stickers:** Click and drag directly on the weapon model with scale, rotation, opacity, nudge, opposite-side mirroring, and custom `.png` sticker support (`textures/stickers/custom/`).
- **4 Native EFT Mastery Achievements & 2 Quest Unlocks:**
  - *Gold* (`100` kills & `25` headshots), *Platinum* (`300` kills & `50` PMCs), *Damascus* (`500` kills, `100` headshots & `20` bosses), *Dark Matter* (`1000` kills, `200` PMCs & `50` bosses) with raid completion popups and retroactive stat sync.
  - *Harmonic Breach* (*The Punisher - Part 6*) and *Solar Nova* (*Collector*).
- **Server-Backed Persistence & Insurance Returns:** Saved per profile in `SPT_Runtime/user/MasteryCamo/<profileId>.json` across raids, stash icons, and insurance returns.
- **Tiered Bot & Boss Camo Spawns:** 12 configurable tiers (`Scav`, `PmcT1`..`PmcT8`, `Raider`, `Guard`, `Boss`) + per-`WildSpawnType` `RoleOverrides` in `BepInEx/config/MasteryCamo/bot_tiers.json`. Unlooted bot guns stay ephemeral in memory; extracting alive promotes looted camo weapons permanently.
- **Optional Live Preset Editor (`EnablePresetEditor`):** Mode-aware FX controls, HSV color wheel popup, optional tooltips, and debug capture/dump tools.
- **Full EN / RU Localization:** Automatically follows EFT client language (overridable via F12 `General -> Language`), with localized EN/RU achievements.

## Compatibility

- **All Vanilla & Modded Weapons:** Works universally with weapons and attachments added by any weapon mod (runtime material patching with weapon-space triplanar projection; no hardcoded weapon ID lists or vanilla `.bundle` edits).
- **Graphics & FX Mods:** Tested with **Amands's Graphics** (`AmandsGraphics`) and **HollywoodFX** (`HollywoodFX` / `HollywoodGraphics`).
- **Other Camo Mods:** Avoid applying another weapon-camo mod that overrides `Renderer.sharedMaterials` or `WeaponPreview` to the same weapon at the same time.

## Installation (SPT `~4.1.6`)

1. Download `MasteryCamo-1.1.0.7z` from the release link.
2. Extract with **7-Zip** directly into your SPT root folder (where `EscapeFromTarkov.exe` is located) so it merges:
   - `BepInEx/plugins/MasteryCamo/`
   - `SPT_Runtime/user/mods/MasteryCamo/`
3. Launch the SPT server and client.

Your saved weapons, global module rules (`template_layers.json`), bot tier config (`bot_tiers.json`), and editor overrides (`camos/overrides/`) live outside the core mod binaries and persist across updates.

## Configuration (BepInEx F12 Menu)

- **General:** `Language` (`Auto` / `English` / `Russian`)
- **Preview:** `HighlightColor`
- **Progression:** `UnlockAll` (`false` default)
- **Reactivity:** `EnableKillstreakReactivity` (`true`), `KillsForMaxReactivity` (`6`), `MaxReactiveLevel` (`2.0`)
- **BotCamos:** `EnableBotCamos` (`true`), `PersistLootedBotCamos` (`true`), per-tier spawn chances (`Scav: 5%`, `PMC T1-T8: 12%`, `Raider/Guard: 25%`, `Boss: 75%`)
- **Debug:** `EnablePresetEditor` (`false`), `ShowEditorTooltips` (`false`), `CaptureScreenshotKey` (`F10`)

## Links & Custom Camos

- **Source Code (MIT License):** https://github.com/Spangls/MasteryCamo
- **Guide to Adding Custom Camos (Textures, JSON Presets & Shaders):** https://github.com/Spangls/MasteryCamo/blob/main/docs/ADDING_CAMOS.md
- **Architecture & Developer/Agent Guide:** https://github.com/Spangls/MasteryCamo/blob/main/ARCHITECTURE.md
