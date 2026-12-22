# MasteryCamo Architecture

## 1. Overview & Scope

`MasteryCamo` (`v1.1.0`) is a client + server mod for **SPT 4.x** (`~4.1.6`, EFT `0.16.9`) providing multi-layer weapon camouflage finishes, animated shader Mastery camos, killstreak reactivity, projected stickers, selective per-module layer rules, tiered bot spawns, and native EFT Mastery achievements without mutating vanilla `.bundle` files or item `upd` schemas.

## 2. Data Model, Persistence & Insurance

- **Weapon-Root Binding (`Item.Id`):** Camos, category toggles, global texture transforms (`TextureScale`, `TextureRotationSteps`, `TextureOffsetX/Y`), per-slot `ModuleOverrides`, and up to 8 `Stickers` are bound to the weapon instance ID (`WeaponId`).
- **Server-Backed Per-Profile Storage:** `MasteryCamo.Server` persists assignments per profile in `<SPT_Runtime>\user\MasteryCamo\<profileId>.json` (resolved relative to the server mod folder, outside mod binaries for clean upgrades) over `/masterycamo/assignments` routes, with local client fallback and legacy migration in `BepInEx\config\MasteryCamo\assignments.json`.
- **Ephemeral Bot Raid Storage & Extraction Promotion:** `BotCamoDistributor` loads `BepInEx\config\MasteryCamo\bot_tiers.json` (12 default tiers + optional `WildSpawnType` `RoleOverrides`, resolving preset IDs, relative PNG paths, or bare PNG filenames) and assigns temporary in-memory camos to AI weapons via `CamoStore.SetEphemeral`. `CamoStore` checks permanent assignments first and ephemeral raid entries second; on valid extraction (`Player.OnGameSessionEnd` with `Survived`/`Runner`/`Transit`, with `GameWorld.Dispose` fallback), `PromoteExtractedWeapons` persists equipped looted bot weapons, then `GameWorld.Dispose` clears ephemeral state.
- **Insurance ID Remapping:** `MailInsuranceRemapPatch` wraps `MailSendService.ProcessItemsBeforeAddingToMail` on the server to track `oldId -> newId` across `ItemExtensions.ReplaceIDs`, preserving camo/sticker assignments on returned insured weapons.
- **Global Per-Template Layer Rules:** `TemplateLayerStore` persists user-defined module layer defaults by EFT template ID (`StringTemplateId`) in `BepInEx\config\MasteryCamo\template_layers.json`, editable via `Shift+LMB` in the **Parts** tab.
- **Catalogs & Source-Keyed Thumbnail Cache:**
  - `CamoCatalog` manages built-in presets, `camos/*.json`, `addons/<AddonName>/` self-contained packs (presets, bundles, textures, stickers), `camos/overrides/*.json` (`CurrentPresetSchemaVersion = 61`), and recursive `textures/camos/` discovery (including the bundled 34-texture `BotPack/`).
  - `ThumbnailCache` saves `96x96` `.mcthumb` caches keyed by preset ID + FNV-1a hash of the source texture filename, pruning stale/orphaned entries on reload and throttling per-frame builds/reads.
  - `StickerCatalog` loads `textures/stickers/` (supporting `custom/` live reload and optional `stickers_presets.json` unlock rules).

## 3. Layer Precedence & Zone Masking

1. **Non-Paintable Exclusion:** `CamoLayerClassifier` skips optics lenses/reticles, glass, laser beams, muzzle flash/smoke VFX, and fabric/leather (`strap`, `cloth`, `leather`).
2. **Override & Auto Classification Precedence (for any weapon with an assigned camo):**
   1. **Per-Weapon Slot Override:** Canonical slot-path overrides (`ModuleOverrides`, e.g. `root` or `mod_barrel/mod_gas_block`) -> `Layer1`, `Layer2`, `Layer3`, or `Stock` (`None`). Overrides category toggles and UV zone masks uniformly for that module.
   2. **Global Template Rule:** `template_layers.json` entry matching `item.StringTemplateId`.
   3. **Category Toggles + Auto Classification:** `Optics`, `Muzzle`, `Magazine`, `Tactical`, `Foregrip` toggles combined with `ClassifySlot` (receivers/handguards/chassis/stocks -> `Layer1`; buffer tubes/adapters/folding hinges/rubber buttpads, barrels, pistol grips, attachments -> `Layer2`; charging handles, mounts, gas blocks, triggers/details -> `Layer3`) and optional UV RGB `masks/<tpl>.png`.

## 4. Verified EFT `0.16.9` Hook Surface

Verified statically against `Assembly-CSharp.dll` and `SPTarkov.Server.Core.dll` by [Tests/CheckClientHooks.ps1](Tests/CheckClientHooks.ps1) (27 `ModulePatch` classes on the client, including type/member checks for `EFT.GameWorld.MainPlayer`, `EFT.Profile`, `EFT.ProfileInfo`, `EFT.ProfileSettings`, `EFT.WildSpawnType`, `EFT.ExitStatus`, and `EFT.InventoryLogic.Inventory.AllRealPlayerItems`):

- **Context Menu & Preview UI:** `ItemUiContext.GetItemContextInteractions`, `ContextInteractions<T>`, `ItemObserveScreen<T,U>` (`CreateModSlotViews`, `Close`), `WeaponPreview` (`CG_SetupItemPreview`, `Rotate`), `ScrollTrigger.OnScroll`, `ClientApplicationInitOperation.CursorVisibilityChangedHandler`.
- **Lifecycle, Bot Spawns & Pooling Isolation:** `ObjectsFactory.CreateItemAsync`, `Firearms.SetupMod` / `Firearms.RemoveMod` (reload sync for magazines/mods + `WeaponSlotBone` rest-pose matrix cache), `AssetPoolObject.ReturnToPool` / `OnDestroy`, `ItemExtensions.CloneItemInternal`, `Player.Init` (15-param prefix checking `aiControlled && profile != null` for tiered bot camos), `Player.OnGameSessionEnd` (promotes looted bot weapons on `Survived`/`Runner`/`Transit`), `GameWorld.OnGameStarted` / `Dispose` (raid cleanup), `Player.OnBeenKilledByAggressor`.
- **Rendering & Stash Icons:** `HotObject.SetTemperatureToRenderer`, `RainCondensator` (`OnEnable`, `UpdateValues`, `OnDisable`), `IconsHash` (`GetItemHash`, `HashForItem`), `Item.RaiseRefreshEvent`, `ShaderReplacer.Replace`, `ChatScreen.Show`, `TransferItemsScreen.Show`.
- **Localization:** `EFT.LocalizationManager` (`Instance`, `Culture`) for automatic EN/RU UI switching.

### Material Isolation Rule
Never mutate `Renderer.sharedMaterial` directly. Always instantiate tracked per-renderer materials keyed to owning `AssetPoolObject` instances and restore `OriginalSharedMaterials` on pool return, mod removal, or destroy.

## 5. Shaders & Preview Rendering (`Unity 2022.3.43f1`)

- **Core Uber-Shader (`MasteryUberCamo.shader`):** Gamma-aligned (`m_ActiveColorSpace: 0`) Built-in RP Deferred-compatible `StandardSpecular` Surface Shader bundled in `Assets/Bundles/masterycamo_shaders.bundle`, loaded via `AssetBundle.LoadFromMemory` for live hot-reload.
- **Modular Custom Shaders (`MasteryCamoCommon.cginc`):** Shared include extracting weapon-space triplanar mapping, L1/L2/L3 compositing, EFT detail/gloss preservation, studio/raid reflections, and 8-slot projected stickers so standalone shaders stay small and fast without touching `MasteryUberCamo.shader`.
  - `MasteryCamoAddonTemplate.shader`: minimal SDK starter template for custom/addon shaders.
  - `MasteryScrollingCamo.shader` (`MasteryCamo/ScrollingTexture`): built-in reusable scrolling wrap shader with native EFT Z-up weapon-space triplanar mapping (consistent upright orientation and scroll direction across `±X` and `±Y` faces), `-frac(speed * _Time.y)` drift-free scrolling, tilt angle, saturation/brightness tuning, and `_PreviewLift`-calibrated self-lit emission (powers `Cat-Girl Smile`).
  - Client prefix matching: `CamoMaterialManager.IsMasteryCamoShader` and `ShaderReplacerReplacePatch` match the `"MasteryCamo/"` shader name prefix so live uniform updates, stickers, and stash icons work uniformly across modular shaders.
- **Weapon-Space Triplanar & Details:** Samples in weapon-root local space (with rest-pose matrix normalization for `Patrol` animations and reloads), preserving `_BumpMap` normals/wear, global scale/90-deg rotation/XY offset, and Gamma-calibrated procedural studio reflections (`WorldReflectionVector`) with smoothness-scaled dielectric `F0` suppression.
- **Mastery Modes:**
  - Mode `1`: Animated Dual-Depth Cosmic Nebula + Plasma Veins + Sparkles
  - Mode `2`: Iridescent Crystal Facets (reserved for future rework)
  - Mode `3`: Mastery Brushed/Mirror Metal (`Damascus (MW19)`)
  - Mode `4`: Dual-Depth Timascus Parallax
  - Mode `5`: Converging Self-Lit Tech Mosaic (`Harmonic Breach`, driven by `_WeaponLengthAxis`)
  - Mode `6`: Etched Gloss/Matte Mask
  - Mode `7`: Relief Forged Metal & Polymer (`Platinum`, `Gold`)
  - Mode `8`: Chaotic Curl-Advected Fluid (`Dark Matter` default ramp; `UseCustomPalette = true` for `Solar Nova` & future JSON-only Mastery camos) with luminance-preserving nebula tint mask, flowing stars, reactive metallic glitters with dual-tier halos, baked flowing L2 relief (`dark_matter_obsidian_l2.png`), and optional reactive L2 crevice embers (`_L2EmberStrength`, `_L2EmberColor`)
- **Projected Stickers:** Up to 8 shader-projected slots (`_StickerTex0..7`, `_StickerMatrix0..7`, `_StickerDir0..7`) with optional opposite-side mirroring and single-pass surface compositing.
- **Preview Tooling:**
  - **Dual-Panel IMGUI:** Top-left controls panel (debug `Dump` / `Shot (F10)` / `3x Burst` buttons gated behind `Debug -> EnablePresetEditor`) + right workspace tabs (`Camos`, `Parts`, `Stickers`, optional mode-aware `Editor` with floating `ImGuiColorPickerPopup` HSV wheel and toggleable tooltips).
  - **`PreviewPartHighlighter`:** Translucent mesh overlay (`Graphics.DrawMesh`) + `OnPostRender` 3D oriented bounding wireframe (`GL.LINES`) with real-time pick-mode cursor raycasting.
