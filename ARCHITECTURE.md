# MasteryCamo Architecture

## 1. Goal & Pilot Scope

Universal client-side weapon camouflage overlay for vanilla EFT `0.16.9` and modded weapons (e.g., `WTT-Armory`), focused on high-detail mastery camos (BO6 Dark Matter aesthetic: animated cosmic layers, parallax depth, Fresnel iridescence, glowing emissive veins) and clean UX.

- **Pilot Weapon:** Vanilla `MCX-SPEAR` (upper/lower receiver, barrel, handguard, stock, pistol grip) plus a small set of popular universal attachments (magazine, foregrip, optic) for RGB mask validation.
- **Non-goals for v1:** No server-side item template cloning, no custom 3D mesh ripping/rigging, and no independent per-attachment paint state tree (avoids recursive rail-on-rail complexity).

## 2. Data Model & Persistence

- **Weapon-root binding (`_id`):** Camo selection is bound strictly to the root weapon instance `Item.Id` (`_id`).
- **Storage:** Local client JSON store (`camo_assignments.json` or per-weapon JSON in plugin config/data folder). We do NOT mutate EFT's core `upd` schema so vanilla serialization, presets, and flea/trader logic remain untouched.
- **Presets (`camos/*.json`):** Each camo preset defines metadata, thumbnail path, shader properties (textures, colors, tiling, emission, Fresnel, scroll speeds, metallic/smoothness), and an optional `UnlockRequirement` object (reserved for future EFT quest/achievement gating).
- **Attachment Category Toggles:** UI exposes simple per-weapon or global category overrides (e.g., paint optics / muzzle devices / magazines vs leave stock) without needing per-slot trees.

## 3. Two-Tier Zone Masking (Universal + Pixel-Accurate)

Original EFT and mod `.bundle` files are never modified.

### Tier 1: Automatic Fallback (100% of Vanilla & Modded Weapons)
1. Traverse the weapon `GameObject` hierarchy and collect `Renderer` components.
2. Automatically skip non-paintable parts by shader/material/name heuristics (optic lenses, collimator reticles, glass, muzzle flash/smoke FX, laser beams).
3. Assign a logical paint layer based on item/slot category:
   - **Layer 1 (Primary):** Receivers (upper/lower), handguards, stocks, chassis.
   - **Layer 2 (Secondary):** Magazines, pistol grips, foregrips, barrels, muzzle devices.
   - **Layer 3 (Accent):** Charging handles, selectors, small rail/hardware parts (or fallback to Layer 2).

### Tier 2: Optional RGB UV Masks (`masks/<tpl>.png` or `masks/<tpl>_<matName>.png`)
- Maps straight onto the item's native UV layout:
  - **R channel:** Layer 1 (Primary camo / Mastery effect)
  - **G channel:** Layer 2 (Secondary material: matte black, carbon, gold, secondary pattern)
  - **B channel:** Layer 3 (Accent trim / highlights)
  - **Black / Alpha = 0:** Unmodified stock texture (rails, markings, screws, rubber, bolt carrier)
- **Workflow Tooling:** Built-in debug action to dump `_MainTex` PNGs of all attachments on the inspected weapon, plus hot-reload of masks and presets without restarting EFT.

## 4. Verified EFT `0.16.9` Hook Surface

Observed via `Mono.Cecil` inspection of `7Bpencil.WeaponCamoAndStickers.dll` and `7Bpencil.MaterialEditor.dll` running on EFT `0.16.9.40743` (exact signatures in `Assembly-CSharp.dll` to be verified during Step 1/2/5):

- **Context Menu & Preview UI:**
  - `ItemUiContext.GetItemContextInteractions` & `InteractionButtonsContainer` (inject "Camo..." entry on weapons)
  - `WeaponModdingScreen` (`CreateModSlotViews` to hide mod slot pins during camo preview, `Close`)
  - `WeaponPreview` (`SetupItemPreview`, `Rotate`) & `ScrollTrigger.OnScroll` + cursor visibility
- **Item, Attachment & Pool Lifecycle:**
  - `ObjectsFactory.CreateItemAsync` (initial weapon/item prefab creation)
  - `WeaponPrefab.InitHotObjects`
  - `Firearms.SetupMod` / `Firearms.RemoveMod` (apply camo to incoming magazines during reload; strip overrides when ejected/removed)
  - `AssetPoolObject.ReturnToPool` & `AssetPoolObject.OnDestroy` (mandatory cleanup before pooling)
  - `ItemExtensions.CloneItemInternal` (handle cloned weapon instances)
- **EFT Rendering & Stash Icons:**
  - `HotObject.SetTemperatureToRenderer` (barrel/suppressor thermal glow compatibility)
  - `RainCondensator` (`OnEnable`, `UpdateValues`, `OnDisable`) (wetness shader property conflicts)
  - `IconsHash.GetItemHash` / `IconsHash.HashForItem` & `ItemIconCreator` (stash thumbnail invalidation so painted weapons show camo in stash while loose magazines stay stock)

### Material Isolation Rule
Never mutate `Renderer.sharedMaterial` directly; doing so leaks camos across pooled instances, bots, and loose magazines. Always create per-instance materials (or `MaterialPropertyBlock` where shader uniforms suffice) tracked per `AssetPoolObject`, and restore original `sharedMaterials` cleanly in `AssetPoolObject.ReturnToPool` / `OnDestroy`.

## 5. Uber-Shader Design (`Unity 2022.3.43f1`)

A single compiled `.bundle` containing a Built-in RP Deferred-compatible Standard Surface Shader, fully driven at runtime by JSON preset parameters so new camos never require Unity rebuilds.

- **Projection:** Triplanar mapping in **weapon-root local space** (guarantees uniform pattern scale across attachments with mismatched UV densities), with optional UV-space toggle.
- **Surface Integrity:** Samples original `_BumpMap` (normal map), `_SpecGlossMap` / smoothness, and wear so screws, serrations, and scratches remain crisp under camo.
- **Mask Blending:** Reads optional RGB mask texture; falls back to uniform layer weight (from Tier 1) when no mask is present.
- **Mastery Camo Pipeline (BO6 Dark Matter target):**
  - Dual scrolling noise / nebula layers with configurable UV velocity
  - View-tangent parallax offset for depth illusion under the surface
  - Fresnel iridescent color ramp (e.g., deep violet -> magenta -> cyan)
  - Emissive vein/crack mask (`_Emission` compatible with EFT bloom & lighting)
  - Metallic / Gold / Platinum response parameters
  - `_ReactiveLevel` float (`0..1+`) for future killstreak scaling
- **EFT Compatibility:** Proper G-Buffer output in Deferred rendering, shadow casting/receiving, NVG/thermal readability, and safe coexistence with `HotObject` / `RainCondensator`.

## 6. Stickers Architecture (Optional Step 6)

**Decision:** Do NOT build a `CommandBuffer` decal projection pass with 3D transform gizmos (high complexity, ~60% of `7Bpencil.WeaponCamoAndStickers`'s codebase, extra Deferred render pass overhead).

**Chosen Design:** **Shader-Projected Sticker Slots** built directly into the uber-shader:
- 2 to 4 fixed sticker slots (`_StickerTex0..3`, `_StickerMatrix0..3` as weapon-local inverse projection matrices, `_StickerAngleFade`).
- **Placement UX:** Click directly on the 3D weapon in the camo preview (raycast hit point + surface normal builds the local projection matrix), plus simple scale and rotation sliders in the side panel.
- **Advantages:** Zero extra draw calls, zero G-Buffer conflicts, blends cleanly above Dark Matter/camo layers while preserving the weapon's underlying normal map.
