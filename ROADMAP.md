# MasteryCamo Roadmap

Work is split into small, self-contained steps so each session fits comfortably within weekly usage limits and produces a verifiable checkpoint.

## Step 0: Project Context & Architecture (Done)
- Created [AGENTS.md](AGENTS.md), [ARCHITECTURE.md](ARCHITECTURE.md), and [ROADMAP.md](ROADMAP.md).
- Audited local EFT `0.16.9.40743` / SPT `4.1.6` environment and reference hook surface.

## Step 1: Plugin Skeleton, Context Menu & 3D Preview UI (Implemented - Pending In-Game Test)
- **Needs Unity?** No (C# / `.NET Framework 4.7.2` only).
- **Goal:** Build the BepInEx plugin project and open a clean camo selection window from the weapon right-click menu.
- **Deliverables:**
  - `MasteryCamo.Client.csproj` referencing EFT `0.16.9` / BepInEx / SPT `4.1.6`.
  - Verified Harmony patches (against `Assembly-CSharp.dll`) for context menu item ("Camo...") and `WeaponModdingScreen` / `WeaponPreview` reuse (hiding mod slot pins).
  - Side panel UI: category tabs, camo tile grid with hover title tooltip, clear/reset button.
  - JSON preset loader (`camos/*.json`) + local assignment persistence (`_id` -> camo preset ID), using a couple of sample textures from `7Bpencil` locally for UI testing.
- **Done when:** Compiles cleanly; clicking "Camo..." on a weapon in stash opens the full 3D preview + tile selector and persists selection per weapon `_id`.

## Step 2: Weapon/Mod Material Lifecycle, Reload Hook & Texture Dumper (Implemented - Pending In-Game Test)
- **Needs Unity?** No (C# only).
- **Goal:** Track weapon/mod instantiation, pooling, and reload swaps reliably, plus add mask-authoring debug tools.
- **Deliverables:**
  - Harmony patches for `ObjectsFactory.CreateItemAsync`, `Firearms.SetupMod`, `Firearms.RemoveMod`, `AssetPoolObject.ReturnToPool`, `AssetPoolObject.OnDestroy`, `ItemExtensions.CloneItemInternal`, `HotObject`, `RainCondensator`.
  - Material manager using per-instance materials / `MaterialPropertyBlock` (Tier 1 slot categorization + lens/reticle/FX exclusion) with placeholder tint/texture overlay.
  - Proper reload behavior: magazines inserted into a painted weapon adopt its camo; ejected/pooled magazines revert to stock.
  - Debug tools in preview UI: "Dump `_MainTex` PNGs" for inspected weapon attachments and "Hot-Reload Masks & Presets".
- **Done when:** Placeholder camo renders on `MCX-SPEAR` in preview and in-raid, survives reload without leaking onto loose mags or bots, and dumps clean UV PNGs for mask painting.

## Step 3: Unity `2022.3.43f1` Project & Dark Matter Uber-Shader (Implemented & Compiled - Ready for Step 4 Integration)
- **Needs Unity?** Yes (`Unity 2022.3.43f1` installed by user).
- **Goal:** Compile the single reusable `.bundle` containing the Deferred-friendly mastery uber-shader.
- **Deliverables:**
  - Minimal Unity `2022.3.43f1` project under `d:\SPT\_src\MasteryCamo\Unity\`.
  - HLSL Standard Surface Shader: 3-channel RGB mask support + Tier 1 fallback, weapon-local triplanar projection, original `_BumpMap` / smoothness preservation, metallic/gold/platinum, dual scrolling nebula noise, parallax depth, Fresnel iridescence, emissive veins, `_ReactiveLevel`.
  - One-click Editor build script (`BuildAssetBundles`) outputting `masterycamo_shaders.bundle`.
- **Done when:** `.bundle` builds with zero shader compiler errors for DX11 and loads into EFT `0.16.9` without pink/missing-shader fallback.

## Step 4: Shader Integration, MCX-SPEAR Pilot Masks & Starter Mastery Presets (Implemented - Pending In-Game Test)
- **Needs Unity?** Only if shader tweaks are needed after first in-game test.
- **Goal:** Connect the uber-shader to the C# material manager and validate on the `MCX-SPEAR` pilot build.
- **Deliverables:**
  - Bind shader properties from JSON preset definitions + noise/vein textures.
  - RGB mask loader (`masks/<tpl>.png`) wired into material binding.
  - 5-6 starter presets: BO6-style Dark Matter, Gold, Platinum, Polyatomic-style geometric, 2-tone tactical, tiled camo.
  - Pilot RGB masks for `MCX-SPEAR` core parts + 3-4 popular attachments (mag, foregrip, optic).
- **Done when:** `MCX-SPEAR` renders crisp multi-layer Dark Matter and other starter presets in preview and raid with stock details (rails, screws, lenses) preserved.

## Step 5: Stash Icons, Category Toggles & EFT Lighting Polish (Implemented - Pending In-Game Test)
- **Needs Unity?** Only if lighting/NVG adjustments require shader tweaks.
- **Goal:** Make painted weapons look complete in inventory and under all EFT lighting conditions.
- **Deliverables:**
  - `IconsHash` / `ItemIconCreator` patches so painted weapons generate updated stash thumbnails while unattached mags remain stock.
  - UI toggles for attachment categories (optics, muzzles, magazines, tactical devices).
  - In-raid verification pass: shadows, NVG, thermals, rain wetness, barrel heat glow.
- **Done when:** Stash icons match applied camos, category toggles work live, and no rendering artifacts appear under NVG/rain/combat.

## Step 6 & 6.1: Shader-Projected Stickers (Implemented - Pending In-Game Test)
- **Needs Unity?** Yes (re-export `.bundle` with 8 sticker slot uniforms + double-sided mirror support).
- **Goal:** Allow placing up to 8 image stickers directly onto the weapon over camos or stock surfaces.
- **Deliverables:**
  - `_StickerTex0..7` (shared DX11 sampler) + local projection matrices + normal/auto-depth fade + double-sided mirror toggle in `MasteryUberCamo.shader`.
  - Raycast click & hold-LMB drag-to-place in 3D preview + live uniform updates without material rebuilds + scale/rotation/opacity/side-snap/clear controls in UI.
  - Persist sticker placements alongside weapon camo assignment; rest-pose matrix cache fixing PMC menu `PATROL` animation offset & reload magazine placement; `ShaderReplacer.Replace` Prefix preserving stash icon matrices.
  - Stickers directory open button + auto-reload on menu open.
- **Done when:** Stickers project cleanly over Dark Matter or stock surfaces across preview, stash icons, PMC menu, and hideout reloads.

## Step 7: Killstreak Reactivity & Quest/Achievement Progression (Optional)
- **Needs Unity?** No (drives existing `_ReactiveLevel` shader scalar).
- **Goal:** Add gameplay progression and dynamic mastery feedback.
- **Deliverables:**
  - Raid kill counter hook scaling `_ReactiveLevel` (intensity/glow/color shift) on reactive mastery camos.
  - Optional `UnlockRequirement` evaluation against EFT quests/achievements in player profile.
- **Done when:** Mastery camos evolve visually during a raid streak and presets respect unlock state when enabled.
