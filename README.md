# MasteryCamo

A Call of Duty-inspired weapon camouflage, animated Mastery finish, projected sticker, and achievement progression mod for **SPT 4.x** (`~4.1.0`).

> [!NOTE]
> **Current Version:** `0.1.0` (early release / work in progress)
>
> This mod was developed with the assistance of AI tools. Because `0.1.0` is an early release and includes server-side achievement & assignment persistence, back up your SPT profile before installing, and avoid applying another weapon-camo mod to the same weapon at the same time.

## Features

- **3-Layer Weapon Camo System**
  - Separates finishes into **Primary** (receivers, handguards, barrels, chassis), **Secondary** (stocks, grips, magazines, optics, muzzles, tactical devices, foregrips), and **Hardware** accents.
  - Preserves original Escape from Tarkov surface wear, engravings, and normal/specular details underneath the finish.
  - Quick per-category toggles right inside the customization menu to include or exclude **Optics**, **Muzzles**, **Magazines**, **Tactical Devices**, and **Foregrips**, plus a dedicated **Parts** tab to override individual weapon modules (`Auto`, `L1`, `L2`, `L3`, `Stock`) per weapon (**LMB**) or globally across all weapons by module template (**Shift+LMB**) with live 3D hover highlighting and click-on-weapon picking.
- **Built-in Camo Finishes**
  - **Mastery:** Gold, Platinum, Polyatomic, Dark Matter, Solar Nova, Damascus (MW19), Harmonic Breach.
  - **Tactical & Solid:** Tactical Two-Tone, Matte Black.
  - Support for dropping in custom `.png`/`.jpg` textures or `.json` presets, with automatic on-disk thumbnail caching so large texture packs browse smoothly.
- **Live 3D Preview & Adjustments**
  - Right-click any weapon in your stash or inventory and select **MASTERY CAMO** to inspect and customize it in a 3D preview window with an optional 6-lamp close-range studio fill rig (configured via F12 `Preview -> StudioLight`, defaulting to `0.0` stock EFT lighting).
  - Adjust pattern **Scale**, rotate textures in **90°** steps, and fine-tune **X/Y offsets** in real time, or click **Reload** to hot-reload camos, `bot_tiers.json`, and the shader `.bundle` without restarting the game.
- **Killstreak Reactivity**
  - Animated Mastery camos dynamically increase their glow and visual intensity as you rack up kills during a raid (with a preview slider in the customization window).
- **Projected Weapon Stickers**
  - Up to **8 sticker slots** per weapon.
  - Click and drag directly on the 3D weapon model to place stickers anywhere, adjust scale and rotation, and mirror stickers onto the opposite side.
  - Supports dropping custom `.png` stickers into `textures/stickers/custom/` (with a folder shortcut and live in-game reload button) as well as optional unlockable preset packs via `stickers_presets.json` (no third-party sticker images are bundled).
- **Native EFT Mastery Achievements**
  - Adds **5 Mastery achievements** (*Gold*, *Platinum*, *Polyatomic*, *Dark Matter*, *Solar Nova*) integrated into Tarkov's achievement system with raid completion popups.
  - Retroactively checks your existing profile stats on startup/profile sync so kills earned before installing the mod still count.
- **Per-Profile Server Persistence & Insurance Support**
  - Camos and stickers are saved per profile on the SPT server (with a local client fallback) and carry over through raids, stash icons, and **insurance returns**.
- **Tiered Bot & Boss Camo Spawns**
  - AI bots (Scavs, level-bracketed PMCs `1-14` through `75+`, Raiders/Rogues/Cultists, Boss Guards, and Bosses) can spawn with weapon camos chosen randomly with equal odds from **12 configurable tiers** in `BepInEx/config/MasteryCamo/bot_tiers.json` (plus optional per-`WildSpawnType` `RoleOverrides`).
  - Includes **12 distinct solid test tier camos** so bot tiers are easy to distinguish right away, ephemeral in-raid storage so unlooted AI guns never bloat your saved data, and automatic persistence when you extract alive with a looted camo gun.
- **Live In-Game Preset Editor (Optional)**
  - Enable `EnablePresetEditor` in the BepInEx F12 menu to unlock a third editor tab for tweaking layer colors, metallic/smoothness, tiling, textures, and Mastery shader parameters in real time, then saving or copying the JSON preset.

## Localization

- **Full English & Russian Support:** The in-game customization menu automatically matches your Escape from Tarkov client language and can be overridden anytime via the BepInEx F12 menu (`General -> Language`: `Auto` / `English` / `Russian`).
- **EFT Mastery Achievements:** Localized in **English** and **Russian**.

## Requirements & Installation

- **SPT:** `~4.1.0`

1. Download the release package (or build from source using `build.ps1` and take the contents of `dist/`).
2. Copy the client plugin folder into your SPT installation:
   - `BepInEx/plugins/MasteryCamo` -> `<SPT>/BepInEx/plugins/MasteryCamo`
3. Copy the server mod folder into your SPT installation:
   - `SPT_Runtime/user/mods/MasteryCamo` -> `<SPT>/SPT_Runtime/user/mods/MasteryCamo`
4. Launch the SPT server and client.

> [!TIP]
> Saved weapon camos, stickers, global module rules (`BepInEx/config/MasteryCamo/template_layers.json`), and bot camo tier mappings (`BepInEx/config/MasteryCamo/bot_tiers.json`) are stored outside the mod folders (`SPT_Runtime/user/MasteryCamo/<profileId>.json` and fallback `BepInEx/config/MasteryCamo/`), so updating or replacing the mod files will not wipe your customized weapons or rules.

## Usage

1. Right-click any weapon in your stash or character inventory and choose **MASTERY CAMO**.
2. Use the **Camos** tab to filter by category, search by name, toggle which attachment types get painted, and tweak scale, rotation, and X/Y offsets.
3. Open the **Parts** tab to inspect individual weapon modules (hover a row to highlight the part in 3D, or enable **Pick on weapon** to click a part directly) and assign `Auto`, `L1` (Primary), `L2` (Secondary), `L3` (Hardware), or `Stock` (**LMB** = this weapon only, **Shift+LMB** = save globally for that module template across all weapons).
4. Switch to the **Stickers** tab, pick a sticker, and click or drag directly on the 3D weapon model to position it.
5. Close the window to save and refresh the stash icon.

### Adding Custom Camos & Stickers

- **Custom Camo Textures:** Place `.png`, `.jpg`, or `.jpeg` files into `BepInEx/plugins/MasteryCamo/textures/camos/` (subfolders are loaded recursively and mapped to categories automatically).
- **Custom JSON Presets:** Place `.json` camo preset files into `BepInEx/plugins/MasteryCamo/camos/`. Preset Editor saves for built-in presets are stored separately in `BepInEx/plugins/MasteryCamo/camos/overrides/` so they persist across mod updates.
- **Custom Stickers:** Place `.png` files into `BepInEx/plugins/MasteryCamo/textures/stickers/custom/` (you can open this folder from the Stickers tab and click refresh without restarting the game).

### Bot & Boss Camo Tiers

- Edit `BepInEx/config/MasteryCamo/bot_tiers.json` (created automatically on first run) to assign any preset ID, relative texture path (`textures/camos/...`), or bare `.png` filename to `Tiers` (`Scav`, `PmcT1`..`PmcT8` for PMC levels `1-14` through `75+`, `Raider`, `Guard`, `Boss`) or `RoleOverrides` (keyed by EFT `WildSpawnType`, e.g. `bossKilla`, `followerBully`).
- When a tier or role lists multiple entries, one camo is picked uniformly at random. Click **Reload** in the customization window to reload `bot_tiers.json` live.

## Configuration (BepInEx F12 Menu)

- **General**
  - `Language` (`Auto` by default: `Auto` / `English` / `Russian`): selects the in-game customization window language (`Auto` follows Escape from Tarkov's language and falls back to English).
- **Preview**
  - `StudioLight` (`0.0` by default, range `0.0-2.5`): controls the 6-lamp close-range studio fill rig inside the 3D customization preview (`0.0` = stock EFT lighting).
  - `HighlightColor` (amber-gold by default): highlight color for hovered weapon modules in the **Parts** tab (mesh tint and 3D boundary outline).
- **Progression**
  - `UnlockAll` (`false` by default): unlocks all camos and preset stickers regardless of achievement or kill requirements.
- **Reactivity**
  - `EnableKillstreakReactivity` (`true` by default): scales Mastery camo glow and effects with raid killstreaks.
  - `KillsForMaxReactivity` (`6` by default, range `1-20`): number of kills in a raid to reach full reactivity.
  - `MaxReactiveLevel` (`2.0` by default, range `0.5-2.5`): maximum reactivity intensity multiplier.
- **BotCamos**
  - `EnableBotCamos` (`true` by default): enables tiered weapon camo assignment on AI bots at spawn (`Player.Init`).
  - `PersistLootedBotCamos` (`true` by default): saves camos on bot weapons carried out of raid when extracting alive.
  - `ChanceScav`, `ChancePmcTier1`..`ChancePmcTier8`, `ChanceRaider`, `ChanceGuard`, `ChanceBoss` (defaults: `Scav: 5%`, `PMC T1-T8: 12%`, `Raider/Guard: 25%`, `Boss: 75%`, range `0-100%`): per-tier weapon camo spawn chance sliders for Scavs, PMC level brackets (`1-14` up to `75+`), Raiders/Rogues/Cultists, Boss Guards, and Bosses.
- **Debug**
  - `EnablePresetEditor` (`false` by default): enables the live Preset Editor tab inside the customization window.
  - `ShowEditorTooltips` (`false` by default): shows detailed parameter tooltips when hovering over controls in the live Preset Editor.

## Planned Features

- Custom weapon tracer and muzzle flash colors
- Animated GIF stickers and camos

## Building from Source

1. If the repository is checked out outside `<SPT>/_src/MasteryCamo`, specify your SPT root directory in one of three ways:
   - Pass `-SptRoot <path>` to `build.ps1`
   - Set the `SPT_DIR` environment variable
   - Create a gitignored `Directory.Build.user.props` defining `<SptRoot>`
2. Run `build.ps1` in PowerShell to compile both the Client plugin (`.NET Framework 4.7.2`) and Server mod (`.NET 10.0`), verify client hooks, and stage the ready-to-install folders into `dist/`.
3. *(Optional, only if modifying shaders)* Run `build_shader.ps1` with **Unity 2022.3.43f1** installed (pass `-UnityExe <path>` or set `UNITY_EDITOR_EXE` if installed in a custom path, with the Unity Editor closed) to rebuild `Assets/Bundles/masterycamo_shaders.bundle`.

## License

[MIT](LICENSE)
