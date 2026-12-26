using System;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public enum PaintLayer
    {
        None = 0,
        Layer1 = 1,
        Layer2 = 2,
        Layer3 = 3
    }

    public enum AttachmentCategory
    {
        Core,
        Optic,
        Muzzle,
        Magazine,
        Tactical,
        Foregrip
    }

    public static class CamoLayerClassifier
    {
        private static readonly string[] ExcludedRendererTokens =
        {
            "muzzleflash", "muzzlejet", "muzzle_jet", "fireport", "smoke", "beam", "laser_beam", "laser_ray", "laser_dot",
            "lens", "lense", "linza", "steklo", "mirror", "optic_front", "front_lens", "objective",
            "glass", "collimator", "reticle", "sight_glass", "scope_glass",
            "hologram", "flare", "patron", "shell", "bullet", "tracer", "heat_haze", "shadow"
        };

        private static readonly string[] ExcludedShaderTokens =
        {
            "optic", "collimator", "lens", "glass", "transparent", "particle", "additive",
            "flare", "thermal", "hologram", "laser", "decal", "smoke", "heat", "shadow",
            "wireframe", "unlit/color", "hidden/"
        };

        private static readonly string[] ExcludedMaterialTokens =
        {
            "lens", "lense", "linza", "steklo", "mirror", "optic_front", "front_lens", "objective",
            "glass", "reticle", "collimator", "optic_glass", "glow", "laser_beam", "laser_ray", "laser_dot",
            "screen", "hologram", "sight_dot", "tritium"
        };

        private static readonly string[] ExcludedMaterialWordTokens =
        {
            "led"
        };

        public static bool IsPaintableRenderer(Renderer renderer)
        {
            if (renderer == null)
                return false;

            if (!Il2CppCast.Is<MeshRenderer>(renderer) && !Il2CppCast.Is<SkinnedMeshRenderer>(renderer))
                return false;

            return !ContainsAnyToken(renderer.name, ExcludedRendererTokens);
        }

        public static bool IsPaintableMaterial(Material mat)
        {
            if (mat == null || mat.shader == null)
                return false;

            if (ContainsAnyToken(mat.shader.name, ExcludedShaderTokens))
                return false;

            if (ContainsAnyToken(mat.name, ExcludedMaterialTokens))
                return false;

            return !ContainsSegmentToken(mat.name, ExcludedMaterialWordTokens);
        }

        public static PaintLayer ClassifySlot(string slotId, Item item, out AttachmentCategory category)
        {
            string s = (slotId ?? string.Empty).ToLowerInvariant();

            if (ContainsAny(s, "mod_scope", "mod_sight_front", "mod_sight_rear", "mod_optic"))
            {
                category = AttachmentCategory.Optic;
                return PaintLayer.Layer2;
            }

            if (ContainsAny(s, "mod_muzzle", "mod_silencer", "mod_flashhider", "mod_compensator"))
            {
                category = AttachmentCategory.Muzzle;
                return PaintLayer.Layer2;
            }

            if (ContainsAny(s, "mod_magazine", "mod_mag"))
            {
                category = AttachmentCategory.Magazine;
                return PaintLayer.Layer2;
            }

            if (ContainsAny(s, "mod_tactical", "mod_flashlight", "mod_laser"))
            {
                category = AttachmentCategory.Tactical;
                return PaintLayer.Layer2;
            }

            if (ContainsAny(s, "mod_charge", "mod_mount", "mod_gas_block", "mod_bipod", "mod_catch", "mod_trigger", "mod_hammer"))
            {
                category = AttachmentCategory.Core;
                return PaintLayer.Layer3;
            }

            if (ContainsAny(s, "mod_foregrip"))
            {
                category = AttachmentCategory.Foregrip;
                return PaintLayer.Layer2;
            }

            if (ContainsAny(s, "mod_pistol_grip", "mod_barrel"))
            {
                category = AttachmentCategory.Core;
                return PaintLayer.Layer2;
            }

            if (ContainsAny(s, "mod_stock"))
            {
                category = AttachmentCategory.Core;
                return IsBufferTubeOrButtpad(item) ? PaintLayer.Layer2 : PaintLayer.Layer1;
            }

            if (string.IsNullOrEmpty(s) || ContainsAny(s, "mod_reciever", "mod_receiver", "mod_handguard", "mod_chassis", "mod_launcher"))
            {
                category = AttachmentCategory.Core;
                return PaintLayer.Layer1;
            }

            category = AttachmentCategory.Core;
            return PaintLayer.Layer2;
        }

        public static PaintLayer RefineLayerByMaterial(PaintLayer baseLayer, string materialName, string rendererName)
        {
            if (baseLayer == PaintLayer.None)
                return PaintLayer.None;

            string mat = (materialName ?? string.Empty).ToLowerInvariant();
            string rend = (rendererName ?? string.Empty).ToLowerInvariant();

            if (ContainsAny(mat, "rubber", "butt_pad", "buttpad", "recoil_pad") ||
                ContainsAny(rend, "rubber", "butt_pad", "buttpad", "recoil_pad"))
            {
                return PaintLayer.Layer2;
            }

            if (ContainsAny(mat, "strap", "cloth", "leather") ||
                ContainsAny(rend, "strap", "cloth", "leather"))
            {
                return PaintLayer.None;
            }

            if (baseLayer == PaintLayer.Layer1 &&
                (ContainsAny(mat, "_details", "_metal") ||
                 ContainsAny(rend, "catch", "bolt", "trigger", "selector", "charge", "button")))
            {
                return PaintLayer.Layer3;
            }

            return baseLayer;
        }

        public static bool ShouldPaintCategory(WeaponCamoAssignment assignment, AttachmentCategory category)
        {
            if (assignment == null)
                return false;

            return assignment.GetCategoryOverride(category) != ModuleLayerOverride.Stock;
        }

        public static PaintLayer ResolveModuleLayer(
            WeaponCamoAssignment assignment,
            TemplateLayerStore templateLayers,
            string slotPath,
            string slotId,
            Item partItem,
            out AttachmentCategory category,
            out bool isExplicitOverride)
        {
            PaintLayer autoLayer = ClassifySlot(slotId, partItem, out category);
            ModuleLayerOverride ov = assignment != null
                ? assignment.GetModuleOverride(slotPath)
                : ModuleLayerOverride.Auto;

            if (ov == ModuleLayerOverride.Auto && templateLayers != null && partItem != null)
                ov = templateLayers.GetEffective(partItem.StringTemplateId, assignment?.PresetId);

            if (ov == ModuleLayerOverride.Auto && category != AttachmentCategory.Core)
            {
                if (assignment != null)
                    ov = assignment.GetCategoryOverride(category);
                if (ov == ModuleLayerOverride.Auto && templateLayers != null)
                    ov = templateLayers.GetEffectiveCategory(category, assignment?.PresetId);
            }

            switch (ov)
            {
                case ModuleLayerOverride.Layer1:
                    isExplicitOverride = true;
                    return PaintLayer.Layer1;
                case ModuleLayerOverride.Layer2:
                    isExplicitOverride = true;
                    return PaintLayer.Layer2;
                case ModuleLayerOverride.Layer3:
                    isExplicitOverride = true;
                    return PaintLayer.Layer3;
                case ModuleLayerOverride.Stock:
                    isExplicitOverride = true;
                    return PaintLayer.None;
                default:
                    isExplicitOverride = false;
                    return ShouldPaintCategory(assignment, category) ? autoLayer : PaintLayer.None;
            }
        }

        private static bool IsBufferTubeOrButtpad(Item item)
        {
            if (item == null)
                return false;

            string prefabPath = item.Template?.Prefab?.path?.ToLowerInvariant() ?? string.Empty;
            string tplName = item.Template?.Name?.ToLowerInvariant() ?? string.Empty;
            string localizedName = string.Empty;
            try
            {
                localizedName = item.Name.Localized(null)?.ToLowerInvariant() ?? string.Empty;
            }
            catch
            {
                // Ignore if localization is unavailable outside main menu.
            }

            return MatchesTubeOrButtpadToken(prefabPath) ||
                   MatchesTubeOrButtpadToken(tplName) ||
                   MatchesTubeOrButtpadToken(localizedName);
        }

        private static bool MatchesTubeOrButtpadToken(string lowerValue)
        {
            if (string.IsNullOrEmpty(lowerValue))
                return false;

            return ContainsAny(
                lowerValue,
                "tube",
                "buffer",
                "adapter",
                "butt_pad",
                "buttpad",
                "butt-pad",
                "recoil_pad",
                "recoil pad",
                "rubber pad",
                "knuckle",
                "hinge",
                "_lock",
                "side_folder",
                "akts",
                "receiver extension",
                "труб",
                "переходник",
                "тыльник",
                "затыльник");
        }

        private static bool ContainsAnyToken(string value, string[] tokens)
        {
            if (string.IsNullOrEmpty(value))
                return false;

            for (int i = 0; i < tokens.Length; i++)
            {
                if (value.IndexOf(tokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static bool ContainsSegmentToken(string value, string[] tokens)
        {
            if (string.IsNullOrEmpty(value))
                return false;

            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                int searchFrom = 0;
                while (searchFrom <= value.Length - token.Length)
                {
                    int idx = value.IndexOf(token, searchFrom, StringComparison.OrdinalIgnoreCase);
                    if (idx < 0)
                        break;

                    int end = idx + token.Length;
                    bool leftOk = idx == 0 || !char.IsLetter(value[idx - 1]);
                    bool rightOk = end == value.Length || !char.IsLetter(value[end]);
                    if (leftOk && rightOk)
                        return true;

                    searchFrom = idx + 1;
                }
            }
            return false;
        }

        private static bool ContainsAny(string lowerValue, params string[] needles)
        {
            for (int i = 0; i < needles.Length; i++)
            {
                if (lowerValue.Contains(needles[i]))
                    return true;
            }
            return false;
        }
    }
}
