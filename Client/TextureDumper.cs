using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Logging;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace MasteryCamo.Client
{
    public static class TextureDumper
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        public static string DumpWeaponTextures(
            string pluginDir,
            GameObject weaponRootObj,
            Weapon weapon,
            CamoMaterialManager materials,
            ManualLogSource logger)
        {
            if (weaponRootObj == null || weapon == null || materials == null)
                return UiLocale.T("Dump unavailable: weapon preview is not active.", "Дамп невозможен: превью оружия не активно.");

            string localized = weapon.ShortName.Localized(null);
            string displayName = string.IsNullOrWhiteSpace(localized) ? weapon.ShortName : localized;
            string folderName = $"{weapon.StringTemplateId}_{SanitizeName(displayName)}";
            string dumpDir = Path.Combine(pluginDir, "dumps", folderName);
            Directory.CreateDirectory(dumpDir);

            Dictionary<Transform, ResolvedPartInfo> slotLookup = materials.BuildSlotLookup(weaponRootObj);
            var dumpedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var manifest = new StringBuilder();
            manifest.AppendLine($"Weapon: {displayName} ({weapon.StringTemplateId})");
            manifest.AppendLine("PartTpl | SlotId | Layer | Category | Renderer | Material | Shader | Size | File");

            int count = 0;
            foreach (Renderer renderer in weaponRootObj.GetComponentsInChildren<Renderer>(true))
            {
                if (!CamoLayerClassifier.IsPaintableRenderer(renderer) || IsLowerLod(renderer.name))
                    continue;

                ResolvedPartInfo part = CamoMaterialManager.ResolvePartForTransform(
                    renderer.transform, weaponRootObj.transform, slotLookup, weapon);
                Item partItem = part.Item;
                string slotId = part.SlotId;
                PaintLayer layer = CamoLayerClassifier.ClassifySlot(slotId, partItem, out AttachmentCategory category);
                string partTpl = partItem != null ? partItem.StringTemplateId : weapon.StringTemplateId;

                Material[] mats = materials.GetOriginalSharedMaterials(renderer);
                if (mats == null)
                    continue;

                for (int i = 0; i < mats.Length; i++)
                {
                    Material mat = mats[i];
                    if (!CamoLayerClassifier.IsPaintableMaterial(mat) || IsLowerLod(mat.name) || !mat.HasProperty(MainTexId))
                        continue;

                    Texture tex = mat.GetTexture(MainTexId);
                    if (tex == null || tex.width <= 0 || tex.height <= 0)
                        continue;

                    string safeMatName = SanitizeName(mat.name);
                    string uniqueKey = $"{partTpl}_{safeMatName}";
                    if (!dumpedKeys.Add(uniqueKey))
                        continue;

                    string fileName = uniqueKey + ".png";
                    string filePath = Path.Combine(dumpDir, fileName);

                    try
                    {
                        byte[] png = ReadTextureToPng(tex);
                        if (png != null && png.Length > 0)
                        {
                            File.WriteAllBytes(filePath, png);
                            count++;
                            manifest.AppendLine(
                                $"{partTpl} | {(string.IsNullOrEmpty(slotId) ? "root" : slotId)} | {layer} | {category} | {renderer.name} | {mat.name} | {mat.shader.name} | {tex.width}x{tex.height} | {fileName}");
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning($"Failed to dump texture '{mat.name}' on '{renderer.name}': {ex.Message}");
                    }
                }
            }

            File.WriteAllText(Path.Combine(dumpDir, "manifest.txt"), manifest.ToString());
            return UiLocale.F("Dumped {0} textures to dumps\\{1}", "Сдамплено {0} текстур в dumps\\{1}", count, folderName);
        }

        private static byte[] ReadTextureToPng(Texture tex)
        {
            RenderTexture prev = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Texture2D readable = null;

            try
            {
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                readable = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                readable.Apply(false, false);
                return ImageConversion.EncodeToPNG(readable);
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                if (readable != null)
                    UnityEngine.Object.Destroy(readable);
            }
        }

        private static bool IsLowerLod(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            return name.IndexOf("LOD1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("LOD2", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("LOD3", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string SanitizeName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "unnamed";

            string cleaned = raw.Replace(" (Instance)", string.Empty);
            var chars = new char[cleaned.Length];
            for (int i = 0; i < cleaned.Length; i++)
            {
                char c = cleaned[i];
                chars[i] = char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_';
            }
            return new string(chars).Trim('_');
        }
    }
}
