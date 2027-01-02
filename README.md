# MasteryCamo

![MasteryCamo](docs/media/cover.png)

A Call of Duty-inspired weapon camouflage, animated Mastery finish, projected sticker, and achievement progression mod for **SPT 5.0** (`~5.0.0`).

> [!NOTE]
> This mod was developed with the assistance of AI tools. Back up your SPT profile before installing or upgrading, and avoid applying another weapon-camo mod to the same weapon at the same time.

## Showcase

### In-Game Preview
![In-Game Preview](docs/media/01_preview.webp)

### Camos, Scale & Offsets
![Camos, Scale & Offsets](docs/media/02_camos_and_scale.webp)

### Per-Module Parts Editor
![Per-Module Parts Editor](docs/media/03_parts_editor.webp)

### Killstreak Reactivity
![Killstreak Reactivity](docs/media/04_reactivity.webp)

### Projected 3D Weapon Stickers
![Projected 3D Weapon Stickers](docs/media/05_stickers.webp)

### Hideout Reload & Persistence
![Hideout Reload & Persistence](docs/media/06_hideout_reload.webp)

### Challenges Progress Tab
![Challenges Progress Tab](docs/media/10_challenges_tab.jpg)

## Features

- **3-Layer Weapon Camo System**
  - Separates finishes into **Primary (`L1`)** (receivers, handguards, barrels, chassis, stocks), **Secondary (`L2`)** (buffer tubes, adapters, folding hinges, rubber buttpads, pistol grips, magazines, optics, muzzles, tactical devices, foregrips), and **Hardware (`L3`)** accents.
  - Preserves original in-game surface wear, engravings, and normal/specular details underneath the finish.
  - 5-layer controls (`Auto`, `L1`, `L2`, `L3`, `Stock`) inside the left panel for **Optics**, **Muzzles**, **Magazines**, **Tactical Devices**, and **Foregrips**, plus a **Parts** tab to override individual weapon modules with live 3D hover highlighting and click-on-weapon picking. Both categories and modules support three click scopes: **LMB** (this weapon), **Ctrl+LMB** (this camo across all weapons), and **Shift+LMB** (global across all camos), with module rules taking precedence over category rules.
- **Built-in Camo Finishes**
  - **Mastery:** `Gold`, `Platinum`, `Damascus (MW19)`, `Dark Matter (BO6)`, `Dark Matter (Custom)`, `Pearl`, `Interstellar`, `Zircon Scale`, `Harmonic Breach`, `Solar Nova (Custom)`, and more.
  - **Event:** `Cat-Girl Smile` (animated diagonally scrolling anime collage wrap over uniform semi-matte black attachments), `Printed` (custom 3D-printed layer-line/normal/gloss shader).
  - **Special & Topo (11 New Finishes):** `Bubblegum Ops`, `Sunset Tropic`, `Frosted`, `Sticker Shock`, `Oni`, `Fire Topo`, `Hot Rod`, `Disperse`, `Urban Flamingo`, `Currents`, and `Black Topo`.
  - **BotPack (34 Seamless Procedural Textures):** 10 pattern families (`digital`, `dragon`, `flora`, `hex`, `reptile`, `splinter`, `spray`, `stripes`, `tiger`, `topo`) automatically grouped into UI categories and used by bot tiers.
  - **Solid & Tactical:** `Tactical Two-Tone`, `Matte Black`.
  - Drop-in support for custom `.png`/`.jpg` textures or `.json` presets, with source-keyed on-disk thumbnail caching so large packs browse smoothly and updated textures refresh automatically.
- **Live 3D Preview & Adjustments**
  - Right-click any weapon in your stash or inventory and select **MASTERY CAMO** to inspect and customize it in a 3D preview window.
  - Adjust pattern **Scale**, rotate textures in **90°** steps, and fine-tune **X/Y offsets** in real time, toggle preview lighting between **Stock** and **Studio** (default), or click **Reload** to hot-reload presets, `bot_tiers.json`, `favorites.json`, textures, and the shader `.bundle` without restarting the game.
  - **Favorite Camos:** Right-click (`RMB`) any camo tile (including locked camos) to pin or unpin it as a favorite at the top of **All** and its category tab with a thin yellow border (stored in `BepInEx/config/MasteryCamo/favorites.json`).
- **Killstreak Reactivity**
  - Animated Mastery camos dynamically increase their glow, sparks/halos, and L2 crevice embers as you rack up kills during a raid (with a preview slider in the customization window).
- **Projected Weapon Stickers**
  - Up to **8 sticker slots** per weapon with click-and-drag 3D placement, scale, rotation, opacity, nudge, and opposite-side mirroring.
  - Drop custom `.png` stickers into `textures/stickers/custom/` (folder shortcut and live in-game reload included) or define unlockable packs via `stickers_presets.json`.
- **Sequential Per-Class Mastery Progression & Native Achievements**
  - Configurable via `BepInEx/config/MasteryCamo/progression.json` (hot-reloadable via **Reload**; see [docs/PROGRESSION.md](docs/PROGRESSION.md) for details and presets).
  - Defaults to **`Sequential`** mode across 8 core weapon classes (+ optional Grenade Launchers as bonus):
    - **Gold** *(per class)*: `60` kills & `20` headshots
    - **Platinum** *(per class, after Gold)*: `100` kills, `30` PMCs & `3` bosses
    - **Damascus** *(all weapons, after 6 Platinum classes)*: `150` headshots
    - **Dark Matter** *(all weapons, after Damascus)*: `150` PMCs & `20` bosses
  - Displays in-raid unlock toast notifications, grants native in-game Mastery achievements on first unlock per tier, and supports switching back to `Global` mode (`v1.0`/`v1.1` achievement thresholds) or `KeepLegacyAchievementUnlocks` for existing profiles.
  - **2 Quest Unlocks:** **Harmonic Breach** and **Solar Nova** are gated behind endgame in-game quests.
  - **Challenges Progress Tab:** Native **Challenges** sub-tab inside the in-game Tasks screen (available both in stash and in raid) showing Global Mastery cards for **Damascus** and **Dark Matter**, aligned per-class **Gold** and **Platinum** progress bars, other unlockable camos and stickers, and **All** / **In Progress** / **Unlocked** filters (classes with unlocked Gold also appear under **Unlocked**).
- **Per-Profile Server Persistence & Insurance Support**
  - Camos, overrides, and stickers persist per profile on the SPT server (with local client fallback) across raids, stash icons, and **insurance returns**.
- **Tiered Bot & Boss Camo Spawns**
  - AI bots (regular AI, level-bracketed PMCs `1-14` through `75+`, elite AI, boss guards, and bosses) can spawn with weapon camos chosen uniformly from **12 configurable tiers** in `BepInEx/config/MasteryCamo/bot_tiers.json` (plus optional per-`WildSpawnType` `RoleOverrides`).
  - Default tiers use the bundled 34-texture `BotPack` and Mastery finishes for bosses. Unlooted bot guns stay ephemeral in memory; extracting alive promotes looted camo weapons to permanent saved assignments.
- **Live In-Game Preset Editor (Optional)**
  - Enable `Debug -> EnablePresetEditor` in the BepInEx F12 menu to unlock the **Editor** tab (mode-aware FX controls, HSV color picker popup, optional slider tooltips) and debug buttons (`Dump (_MainTex)`, `Shot (F10)`, `3x Burst`).

## Localization

- **Client UI:** Automatic English & Russian localization following your game client language, overridable via BepInEx F12 (`General -> Language`: `Auto` / `English` / `Russian`).
- **Achievements:** Localized in **English** and **Russian**.

## Requirements & Installation

- **SPT:** `~5.0.0` (game client `1.3.5.1`, Unity `6000.5.7f1`, IL2CPP / BepInXDX + SPTushonka)
- **Archive Tool:** Extract with [7-Zip](https://www.7-zip.org/) (recommended for `.7z` archives).

1. Download the latest `MasteryCamo-*.7z` archive from Releases (or build & package locally with `build.ps1 -Package`).
2. Extract the archive **directly into your SPT root folder** (containing `BepInEx/` and `SPT_Runtime/`) so it merges:
   - `BepInEx/plugins/MasteryCamo/`
   - `SPT_Runtime/user/mods/MasteryCamo/`
3. Launch the SPT server and client.

> [!TIP]
> Saved weapon camos, stickers, favorite camos (`BepInEx/config/MasteryCamo/favorites.json`), global template layer rules (`BepInEx/config/MasteryCamo/template_layers.json`), bot camo tier mappings (`BepInEx/config/MasteryCamo/bot_tiers.json`), and built-in preset editor overrides (`BepInEx/plugins/MasteryCamo/camos/overrides/`) are stored separately from base mod binaries, so upgrading will not wipe your setup.

## Compatibility

- **All Vanilla & Modded Weapons:** Works universally with weapons and attachments added by any weapon mod (runtime material patching with weapon-space triplanar projection, no hardcoded weapon ID lists or edits to vanilla `.bundle` files).
- **Graphics & FX Mods:** Tested with **Amands's Graphics** (`AmandsGraphics`) and **HollywoodFX** (`HollywoodFX` / `HollywoodGraphics`).
- **Other Camo Mods:** Avoid applying another weapon-camo mod that overrides `Renderer.sharedMaterials` or `WeaponPreview` to the same weapon at the same time.

## Usage

1. Right-click any weapon in your stash or inventory and choose **MASTERY CAMO**.
2. Use the **Camos** tab to filter by category, search by name, right-click any camo tile (including locked ones) to pin favorites to the top of the list, and adjust scale, 90° rotation, and X/Y offsets. Use the 5-layer attachment category buttons (`Auto`, `L1`, `L2`, `L3`, `Stock`) in the left panel to customize **Optics**, **Muzzles**, **Magazines**, **Tactical Devices**, and **Foregrips**.
3. Open the **Parts** tab to inspect individual modules (hover to highlight in 3D, or enable **Pick on weapon**) and assign `Auto`, `L1`, `L2`, `L3`, or `Stock`. For both categories and individual modules: **LMB** = this weapon, **Ctrl+LMB** = this camo across all weapons, **Shift+LMB** = global across all camos (module rules take precedence over category rules).
4. Switch to the **Stickers** tab, select a sticker, and click or drag on the 3D weapon model to place it.
5. Close the window to save and refresh the stash icon.

### Adding Custom Camos & Stickers

- **Simple Textures:** Drop seamless `.png`, `.jpg`, or `.jpeg` files into `BepInEx/plugins/MasteryCamo/textures/camos/<Category>/` and click **Reload**.
- **Custom Presets & Animated Mastery Camos:** See [docs/ADDING_CAMOS.md](docs/ADDING_CAMOS.md) for the complete 3-tier guide (simple textures, JSON presets including Mode 8 custom palettes/embers without Unity, and custom Unity shader modes).
- **Modular Shaders & Addon Packs:** Drop self-contained addon folders into `BepInEx/plugins/MasteryCamo/addons/<AddonName>/` (bundles, presets, textures, stickers; hot-reloadable via **Reload**), or reuse built-in modular shaders (`MasteryCamo/DarkMatterBO6`, `MasteryCamo/DarkMatterCustom`, `MasteryCamo/HarmonicBreach`, `MasteryCamo/PlatinumRelief`, `MasteryCamo/AnisotropicMetal`, `MasteryCamo/ScrollingTexture`, `MasteryCamo/ReliefMetallic`, `MasteryCamo/Printed3D`, and `MasteryCamo/CosmicFlow`) purely from JSON.
- **Custom Stickers:** Place `.png` files into `BepInEx/plugins/MasteryCamo/textures/stickers/custom/`.

### Bot & Boss Camo Tiers

Edit `BepInEx/config/MasteryCamo/bot_tiers.json` (generated on first run) to assign preset IDs, relative texture paths (`textures/camos/...`), or bare `.png` filenames to the 12 AI tier keys under `Tiers` (regular AI, `PmcT1`..`PmcT8`, elite AI, guards, and bosses) or `RoleOverrides` (keyed by in-game `WildSpawnType`, e.g. `<bossRoleId>`). Click **Reload** in-game to apply changes live.

## Configuration (BepInEx F12 Menu)

- **General**
  - `Language` (`Auto`): `Auto` / `English` / `Russian`.
  - `AllowWinterSnowOnWeapons` (`false`): allows winter snow cover to accumulate on top surfaces of painted weapons in raid (`false` matches stock uncamoed weapons with no snow; toggles live without restarting).
- **CamoFilter**
  - `HideAnimeCamos` (`false`): preset toggle that adds/removes `cat_girl_smile` in `HiddenCamos`.
  - `HiddenCamos` (empty): comma-separated list of camo preset IDs to hide from the camo UI, Challenges tab, and bot spawns (existing painted weapons keep their finish).
- **Preview**
  - `HighlightColor` (amber-gold): highlight color for hovered modules in the **Parts** tab.
  - `LightingMode` (`Studio`): preview lighting preset (`Studio` or `Stock`).
- **Progression**
  - `UnlockAll` (`false`): unlocks all camos and preset stickers regardless of achievements or kill requirements.
- **Reactivity**
  - `EnableKillstreakReactivity` (`true`): scales Mastery camo glow, sparkles, and crevice embers with raid killstreaks.
  - `KillsForMaxReactivity` (`12`, range `1-20`): kills needed to reach full reactivity.
  - `MaxReactiveLevel` (`2.0`, range `0.5-2.5`): maximum `_ReactiveLevel` multiplier.
- **BotCamos**
  - `EnableBotCamos` (`true`): enables tiered weapon camos on AI bots at spawn (`Player.Init`).
  - `PersistLootedBotCamos` (`true`): persists camos on bot weapons extracted alive.
  - Per-tier spawn chance sliders across all 12 AI tiers (defaults: `5%` basic AI, `12%` PMC T1-T8, `25%` elite/guards, `75%` bosses).
- **Debug**
  - `EnablePresetEditor` (`false`): unlocks the live **Editor** tab and debug capture/dump buttons (`Dump (_MainTex)`, `Shot (F10)`, `3x Burst`).
  - `ShowEditorTooltips` (`false`): shows parameter tooltips on hover in the **Editor** tab.
  - `CaptureScreenshotKey` (`F10`): hotkey to save a lossless PNG capture into `BepInEx/plugins/MasteryCamo/captures/` (active when `EnablePresetEditor` is enabled).

## Documentation & Building from Source

- **Adding Camos (Players, Modders & Agents):** [docs/ADDING_CAMOS.md](docs/ADDING_CAMOS.md)
- **Mastery Progression (`progression.json`):** [docs/PROGRESSION.md](docs/PROGRESSION.md)
- **Architecture & Hook Surface:** [ARCHITECTURE.md](ARCHITECTURE.md)
- **Developer & AI Agent Guide:** [AGENTS.md](AGENTS.md)
- **Roadmap:** [ROADMAP.md](ROADMAP.md)

To build from source:

1. Point `$(SptRoot)` to your SPT installation via `-SptRoot <path>`, the `SPT_DIR` environment variable, or a gitignored `Directory.Build.user.props` (automatic when checked out at `<SPT>/_src/MasteryCamo`).
2. Run `build.ps1` (or `build.ps1 -Package` to clean `dist/` and produce `dist/MasteryCamo-<version>.7z`) to compile Client (`.NET 10.0` / IL2CPP) and Server (`.NET 10.0`) and run `Tests/CheckClientHooks.ps1`.
3. *(Only when editing shaders)* Run `build_shader.ps1` with **Unity `6000.5.7f1`** installed (close Unity Editor first) to rebuild `Assets/Bundles/masterycamo_shaders.bundle`.

## Planned Features

- Additional Mastery camos
- Custom weapon tracer and muzzle flash colors
- Animated GIF stickers and camos

## License

[MIT](LICENSE)
