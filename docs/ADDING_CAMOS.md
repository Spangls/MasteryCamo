# Adding Camos to MasteryCamo

This guide covers all three ways to create camos for **MasteryCamo**, from drop-in textures to full custom Unity shader modes. It is written for both human modders and AI coding agents.

---

## Tier 1: Simple Seamless Textures (No Code, No Unity)

Best for military patterns, hydro-dips, carbon fiber, spray paint, and flat wraps.

1. Prepare a square seamless `.png`, `.jpg`, or `.jpeg` texture (`1024x1024` or `2048x2048` recommended; avoid `4096x4096` unless strictly needed to keep archives and VRAM compact).
2. Drop it into:
   ```text
   BepInEx/plugins/MasteryCamo/textures/camos/<Category>/my_camo.png
   ```
   - Subfolder names automatically map to UI categories (`Spray`, `Flora`, `Digital`, `Splinter`, `Stripes`, `Topo`, `Tiger`, `Special`, `Solid`, `Unique`, `Event`, `Mastery`).
   - Files placed directly in `textures/camos/` or `textures/camos/pack/` land in `Special`.
   - Avoid naming textures identically to a built-in preset's `Layer1.TexturePath`, `Layer2.TexturePath`, `Layer3.TexturePath`, or `ThumbnailPath` (those files are reserved by their JSON presets and hidden from auto-discovery).
3. Click **Reload** in the in-game **MASTERY CAMO** window. Thumbnails are automatically generated and cached in `cache/thumbs/camos/` (keyed by preset ID + source filename hash, so swapping a file invalidates the old thumbnail automatically).

---

## Tier 2: Multi-Layer JSON Presets & Live Editor (No Unity Required)

Best for multi-material finishes (metal L1 + polymer/relief L2 + bronze/chrome L3), custom gloss/matte masks, and **re-skinned animated Mastery camos** built on top of existing shader modes.

### File Locations

- **New custom presets:** `BepInEx/plugins/MasteryCamo/camos/<your_id>.json`
- **Built-in preset edits (overrides):** `BepInEx/plugins/MasteryCamo/camos/overrides/<built_in_id>.json` (created automatically when saving a built-in preset from the live Editor; survives mod updates).
- **Textures referenced by JSON:** relative to `BepInEx/plugins/MasteryCamo/`, e.g. `"textures/camos/my_pack/primary.png"`.

### Using the Live Preset Editor

1. Open BepInEx config (**F12**) -> `MasteryCamo` -> `Debug` -> enable **`EnablePresetEditor`** (and optionally `ShowEditorTooltips`).
2. Open **MASTERY CAMO** on any weapon and switch to the **Editor** tab.
3. Adjust surface wear (`OriginalDetailStrength`), stock gloss blend (`OriginalGlossStrength`), virtual studio softbox reflection (`StudioReflection`), `TriplanarScale`, individual `L1`/`L2`/`L3` colors/textures/metallic/smoothness, and mode-specific Mastery FX sliders.
4. Use **Save** to write the JSON (built-in presets go to `camos/overrides/`; custom ones to `camos/`). The Editor only shows controls applicable to the currently selected `Mastery.Mode`.

### Layer Roles

| Layer | Default Weapon Parts | Typical Use |
| :--- | :--- | :--- |
| `Layer1` | Receivers, handguards, barrels, chassis, stocks | Main camo pattern or animated Mastery plasma |
| `Layer2` | Buffer tubes, folding hinges, rubber buttpads, pistol grips, magazines, optics, muzzles, tactical devices, foregrips | Secondary contrast material, matte vinyl, forged relief, or Mode 8 flowing obsidian folds |
| `Layer3` | Charging handles, mounts, gas blocks, triggers, small hardware | Clean metallic accent (dark gunmetal, blued bronze, chrome) |

### Available `Mastery.Mode` Values (`0..8`)

| Mode | Name | Best For | Key Parameters |
| :---: | :--- | :--- | :--- |
| `0` | Off | Plain painted / textured camos | `Layer1..3` only |
| `1` | DarkMatter | Dual-depth cosmic nebula + plasma veins + sparkles | `Deep/Mid/High/Vein/Fresnel`, `ScrollAx/Ay/Bx/By`, `ParallaxDepth`, `VeinIntensity`, `SparkleIntensity` |
| `2` | Polyatomic | Iridescent faceted crystal sheen | `Deep/Mid/High/Vein/Fresnel`, `ScrollAx`, `ParallaxDepth`, `VeinIntensity` |
| `3` | Metal | Brushed/mirror metallic wraps (`Damascus (MW19)`) | `FresnelColor`, `FresnelIntensity`, `Layer1/2` PNG textures |
| `4` | Timascus | Dual-depth anodized titanium parallax | `Deep/Mid/High/Fresnel`, `FresnelIntensity`, `ParallaxDepth` |
| `5` | HarmonicBreach | Converging self-lit geometric tech mosaic along barrel axis | `Deep/Mid/High/Vein/Fresnel`, `ScrollAx` (wave speed), `Layer1.TexturePath` (RGB map) |
| `6` | Gloss/Matte | Etched gloss vs pure-black matte contrast | Full-range `#000000..#FFFFFF` B&W mask on `Layer2.TexturePath` |
| `7` | Platinum Relief | Forged/beaten metal + etched polymer (`Platinum`, `Gold`) | `Layer1` patina texture + `Layer2` RGB/A relief map (R=height, G/B=slope, A=micro-height) |
| `8` | DarkMatter BO6 | Chaotic curl-advected fluid vortices + nebula tint mask + flowing stars + reactive glitters/dual halos + baked flowing L2 obsidian relief + optional reactive L2 crevice embers | Full Mode 8 block below |

### Creating a New Animated Mastery Camo Without Unity (Mode 8 Custom Palette)

Mode `8` supports **`UseCustomPalette = true`**, letting you build completely new animated Mastery camos (like `Solar Nova`) purely in JSON without touching HLSL or Unity:

```json
{
  "PresetSchemaVersion": 57,
  "Id": "solar_nova",
  "Name": "Solar Nova",
  "Category": "Mastery",
  "Description": "Molten solar corona fluid with blazing white-gold flares and smoldering volcanic basalt attachments.",
  "PreviewColorHex": "#C42304",
  "PreviewAccentHex": "#FFE066",
  "ThumbnailPath": "textures/camos/solar_nova_thumb.png",
  "OriginalDetailStrength": 0.52,
  "OriginalGlossStrength": 0.28,
  "StudioReflection": 0.44,
  "ProjectionMode": 0,
  "TriplanarScale": 3.85,
  "Layer1": {
    "ColorHex": "#FFFFFF",
    "TexturePath": "textures/camos/dark_matter_fluid.png",
    "Tiling": 1.0,
    "Metallic": 0.12,
    "Smoothness": 0.88
  },
  "Layer2": {
    "ColorHex": "#1D1715",
    "TexturePath": "textures/camos/dark_matter_obsidian_l2.png",
    "Tiling": 1.0,
    "Metallic": 0.24,
    "Smoothness": 0.84
  },
  "Layer3": {
    "ColorHex": "#2A1A14",
    "Metallic": 0.88,
    "Smoothness": 0.72
  },
  "Mastery": {
    "Mode": 8,
    "ApplyToLayer1": true,
    "ApplyToLayer2": true,
    "ApplyToLayer3": false,
    "UseCustomPalette": true,
    "DeepColorHex": "#120201",
    "MidColorHex": "#9E1404",
    "HighColorHex": "#FF7A00",
    "FresnelColorHex": "#FF5500",
    "VeinColorHex": "#FFE066",
    "FresnelPower": 3.6,
    "FresnelIntensity": 0.24,
    "VeinIntensity": 1.0,
    "ScrollAx": 0.06,
    "ScrollAy": 0.006,
    "ScrollBx": -0.013,
    "ScrollBy": 0.015,
    "ParallaxDepth": 0.088,
    "SparkleIntensity": 1.0,
    "GlitterCoreColorHex": "#FFFFFF",
    "GlitterBodyColorHex": "#FFF3A8",
    "GlitterRedHaloColorHex": "#FF1A00",
    "GlitterMagentaHaloColorHex": "#9E0028",
    "GlitterRedHaloStrength": 1.5,
    "GlitterMagentaHaloStrength": 0.55,
    "GlitterRedHaloRadius": 2.2,
    "StarsEnabled": true,
    "StarIntensity": 0.85,
    "StarOcclusion": 1.25,
    "NebulaEnabled": true,
    "NebulaIntensity": 0.6,
    "NebulaSpeed": 0.24,
    "NebulaParallax": 1.1,
    "NebulaColorAHex": "#B80F0A",
    "NebulaColorBHex": "#FF5500",
    "NebulaColorCHex": "#FFBE1A",
    "L2EmberStrength": 1.0,
    "L2EmberColorHex": "#FF4A08"
  }
}
```

Key tips for Mode 8 JSON camos:
- Keep `UseCustomPalette = false` on `dark_matter` so Dark Matter BO6 retains its exact legacy cobalt/violet/magenta ramp.
- Pick **high-contrast glitter colors** against the L1 plasma (e.g., white-hot cores + crimson halos on orange plasma).
- Set `L2EmberStrength` to `0.0` for plain glossy obsidian/vinyl L2, or `0.5–1.5` for reactive glowing embers inside deep `dark_matter_obsidian_l2.png` fold crevices (ramping up from reactivity `0.0` to `2.0`).
- Always provide a dedicated `512x512` `ThumbnailPath` if `Layer1.TexturePath` is a packed channel map (`dark_matter_fluid.png`, `harmonic_breach_map.png`, etc.).
- To ship a built-in preset update in `Client/CamoCatalog.cs`, bump `CurrentPresetSchemaVersion` so existing installs automatically regenerate their base `camos/*.json`.

### Adding Camos to Bot Spawns

Reference any preset ID, relative path (`textures/camos/...`), or bare `.png` filename in `BepInEx/config/MasteryCamo/bot_tiers.json` under the 12 AI tier keys in `Tiers` (regular AI, `PmcT1`..`PmcT8`, elite AI, guards, and bosses) or `RoleOverrides` (keyed by in-game `WildSpawnType`).

---

## Tier 3: Modular Custom Shaders & Addon Packages (Unity `6000.5.7f1` Required)

Use this tier for brand-new animated shader effects without modifying `MasteryUberCamo.shader` (which stays cached for fast Unity builds and guarantees zero regressions on existing camos).

### Requirements

- **Unity `6000.5.7f1`** (must match the SPT 5.0 client player version exactly).
- **Render Pipeline:** Built-in Render Pipeline, **Deferred** rendering.
- **Color Space:** **Gamma** (`m_ActiveColorSpace: 0` in `Unity/ProjectSettings/ProjectSettings.asset`). **Do NOT switch to Linear (`1`)** — Linear washes out dark metals and matte blacks in-game.
- **Close Unity Editor before batch builds** and make sure `Unity/Temp/UnityLockfile` does not exist. Note: Unity's `LicensingClient` needs unrestricted local IPC access if running in a sandboxed environment.

### Modular Shader SDK (`MasteryCamoCommon.cginc`)

Start from `Unity/Assets/MasteryCamo/Shaders/MasteryCamoAddonTemplate.shader`, which includes `MasteryCamoCommon.cginc`. The shared include gives you weapon-space triplanar mapping, `L1`/`L2`/`L3` compositing, original surface detail/gloss preservation, studio/raid reflections, `_PreviewLift`/`_InRaid` calibration, and all 8 projected sticker slots in just a few lines:

```hlsl
MasteryBaseState s = InitMasteryBase(IN);
if (s.masteryMask > 0.001)
{
    // Compute custom procedural color/emission/roughness here using s.localNormal, IN.localPos, _ReactiveLevel, etc.
}
FinalizeMasterySurface(IN, s, o);
```

- **Built-in modular shaders:** Place `MyNewCamo.shader` directly in `Unity/Assets/MasteryCamo/Shaders/`. `MasteryCamoBundleBuilder` automatically validates and packs every `*.shader` in that folder into `masterycamo_shaders.bundle`, while leaving unchanged shaders like `MasteryUberCamo.shader` in Unity's local cache.
- **Third-party Forge addons:** Place assets under `Unity/Assets/MasteryCamo/Addons/<AddonName>/` and run `Tools/MasteryCamo/Build Addon Bundles` to emit `Assets/Bundles/addons/<addonname>.bundle`.

### Addon Folder Layout & `CustomShader` JSON

Self-contained addons install and uninstall as a single folder:

```text
BepInEx/plugins/MasteryCamo/addons/<AddonName>/
├── bundles/
│   └── my_pack.bundle
├── camos/
│   └── my_camo.json
├── textures/
│   └── camos/
│       └── my_tex.png
└── stickers/          (optional custom .png stickers)
```

Relative asset paths inside an addon's JSON resolve inside `addons/<AddonName>/` first, then fall back to `BepInEx/plugins/MasteryCamo/`. Edits saved from the live Editor go to `camos/overrides/` so addon updates never wipe user tweaks.

Attach any custom shader in JSON with the optional `CustomShader` block (no C# changes required):

```json
"CustomShader": {
  "BundlePath": "bundles/my_pack.bundle",
  "ShaderName": "MasteryCamo/MyCustomCamo",
  "Floats": { "_PulseSpeed": 1.2 },
  "Colors": { "_AccentColor": "#26F2D9" },
  "Vectors": { "_WaveParams": [1.0, 0.5, 0.2, 0.0] },
  "Textures": { "_PatternTex": "textures/camos/my_tex.png" }
}
```

- Leave `BundlePath` empty (`""`) to load a shader from the core `bundles/masterycamo_shaders.bundle`.
- **Built-in `MasteryCamo/ScrollingTexture` (no Unity required):** Reference `"BundlePath": ""` and `"ShaderName": "MasteryCamo/ScrollingTexture"` to build animated scrolling wraps purely in JSON using `Layer1.TexturePath` and floats `_ScrollSpeedX`, `_ScrollSpeedY`, `_ScrollAngle`, `_SelfLitStrength`, `_SaturationBoost`, and `_BrightnessGain`. It uses native Z-up weapon-space triplanar mapping so vertical faces (`±X`/`±Y`) stay upright and scroll continuously around corners.
- The live **Editor** tab automatically generates sliders for `Floats` (with bidirectional ranges for `Scroll` and `Angle` keys) and HSV color pickers for `Colors`.
- Custom `.bundle` files are loaded via `AssetBundle.LoadFromMemory` and hot-reload in-game with the **Reload** button.

### Building & Verifying

1. **Rebuild shader bundle:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File build_shader.ps1
   ```
   Confirm exit code `0`, zero HLSL errors, and updated `Assets/Bundles/masterycamo_shaders.bundle`.
2. **Build client + server, verify hooks, and stage `dist/`:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File build.ps1
   ```
   Add `-Package` to clean `dist/` and produce `dist/MasteryCamo-<version>.7z`.
   Always confirm `Tests/CheckClientHooks.ps1` passes (`CheckClientHooks OK`).

---

## Procedural Textures & Visual QA

- **Seamless texture generators (`Tools/Generate-*.ps1`):** Use pure PowerShell + inline C# (`System.Drawing`, `Parallel.For`) with **4D periodic `TorusFbm`** and `2x2` SSAA at `1024x1024`–`2048x2048`. For flowing Damascus/topographic bands without bullseye ovals, combine an integer-periodic directional ramp (`kU * u + kV * v`) with bounded smooth `TorusFbm` warp. Verify wrap continuity (`maxWrapDelta` vs `maxInteriorDelta`).
- **In-game screenshot workflow:** With `EnablePresetEditor = true`, press **`F10`** (`Shot (F10)`) or click **`3x Burst`** (captures 3 frames spaced `1.5s` apart) to save lossless PNGs under `BepInEx/plugins/MasteryCamo/captures/`. Always double-check final brightness/contrast in the **Main Menu or Raid**, not only in the Modding Editor.
