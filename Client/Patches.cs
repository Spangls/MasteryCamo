using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Comfort.Common;
using Diz.Jobs;
using EFT;
using EFT.AssetsManager;
using EFT.Ballistics;
using EFT.CameraControl;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.WeaponModding;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace MasteryCamo.Client
{
    internal static class PatchHooks
    {
        private static void TryEnable(ModulePatch patch, ref int ok, ref int total)
        {
            total++;
            try
            {
                patch.Enable();
                ok++;
            }
            catch (Exception ex)
            {
                Plugin.Instance?.LogWarning($"Failed to enable patch {patch.GetType().Name}: {ex.Message}");
            }
        }

        public static void EnableAll()
        {
            int ok = 0;
            int total = 0;
            TryEnable(new ItemUiContextInteractionsPatch(), ref ok, ref total);
            TryEnable(new WeaponModdingCreateModSlotViewsPatch(), ref ok, ref total);
            TryEnable(new WeaponModdingClosePatch(), ref ok, ref total);
            TryEnable(new WeaponPreviewSetupPatch(), ref ok, ref total);
            TryEnable(new WeaponPreviewRotatePatch(), ref ok, ref total);
            TryEnable(new WeaponPreviewZoomPatch(), ref ok, ref total);
            TryEnable(new CursorVisibilityPatch(), ref ok, ref total);

            TryEnable(new ObjectsFactoryCreateItemAsyncPatch(), ref ok, ref total);
            TryEnable(new FirearmsSetupModPatch(), ref ok, ref total);
            TryEnable(new FirearmsRemoveModPatch(), ref ok, ref total);
            TryEnable(new AssetPoolObjectReturnToPoolPatch(), ref ok, ref total);
            TryEnable(new AssetPoolObjectOnDestroyPatch(), ref ok, ref total);
            TryEnable(new ItemExtensionsCloneItemPatch(), ref ok, ref total);
            TryEnable(new HotObjectSetTemperaturePatch(), ref ok, ref total);
            TryEnable(new RainCondensatorOnEnablePatch(), ref ok, ref total);
            TryEnable(new RainCondensatorUpdateValuesPatch(), ref ok, ref total);
            TryEnable(new RainCondensatorOnDisablePatch(), ref ok, ref total);
            TryEnable(new IconsHashGetItemHashPatch(), ref ok, ref total);
            TryEnable(new IconsHashHashForItemPatch(), ref ok, ref total);
            TryEnable(new ShaderReplacerReplacePatch(), ref ok, ref total);

            TryEnable(new GameWorldOnGameStartedPatch(), ref ok, ref total);
            TryEnable(new GameWorldDisposePatch(), ref ok, ref total);
            TryEnable(new PlayerInitBotCamoPatch(), ref ok, ref total);
            TryEnable(new PlayerOnGameSessionEndPatch(), ref ok, ref total);
            TryEnable(new PlayerOnBeenKilledByAggressorPatch(), ref ok, ref total);
            TryEnable(new ChatScreenShowPatch(), ref ok, ref total);
            TryEnable(new TransferItemsScreenShowPatch(), ref ok, ref total);
            TryEnable(new TasksScreenShowPatch(), ref ok, ref total);
            TryEnable(new TasksScreenShowCurrentTabPatch(), ref ok, ref total);
            TryEnable(new TasksScreenShowMainQuestsPatch(), ref ok, ref total);
            TryEnable(new TasksScreenShowSideQuestsPatch(), ref ok, ref total);
            TryEnable(new TasksScreenShowDailyQuestsPatch(), ref ok, ref total);
            Plugin.Instance?.LogInfo($"Enabled {ok}/{total} client patch(es).");
        }
    }

    internal sealed class ItemUiContextInteractionsPatch : ModulePatch
    {
        private const string InteractionKey = "MASTERY CAMO";

        private static readonly HashSet<EItemViewType> AllowedViewTypes = new HashSet<EItemViewType>
        {
            EItemViewType.Inventory,
            EItemViewType.InventoryWithoutDiscard,
            EItemViewType.Hideout,
            EItemViewType.HideoutAreaStash,
            EItemViewType.EquipmentBuild,
            EItemViewType.WeaponModdingSimple,
            EItemViewType.WeaponModdingInteractable
        };

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemUiContext), nameof(ItemUiContext.GetItemContextInteractions));
        }

        [PatchPostfix]
        private static void Postfix(ContextInteractions<EItemInfoButton> __result, ItemUiContext __instance, ItemContext itemContext)
        {
            bool inRaid = Singleton<AbstractGame>.Instantiated && Singleton<AbstractGame>.Instance.InRaid;
            if (__result == null || __instance == null || itemContext == null || inRaid)
                return;

            Weapon weapon = Il2CppCast.TryAs<Weapon>(itemContext.Item);
            if (weapon == null || !AllowedViewTypes.Contains(itemContext.ViewType))
                return;

            if (Plugin.Instance?.Store != null && !Plugin.Instance.Store.HasSyncedFromServer)
                Plugin.Instance.Store.SyncFromServer(force: false);
            if (Plugin.Instance?.ProgressionStore != null && !Plugin.Instance.ProgressionStore.HasSyncedFromServer)
                Plugin.Instance.ProgressionStore.SyncFromServer(force: false);

            var dynamicDict = __result._dynamicInteractions;
            if (dynamicDict == null)
                return;

            dynamicDict[InteractionKey] = new DynamicContextInteraction(
                $"mastery_camo_{weapon.Id}",
                InteractionKey,
                (Il2CppSystem.Action)(() =>
                {
                    BaseItemContextInteractions baseInteractions = Il2CppCast.TryAs<BaseItemContextInteractions>(__result);
                    if (baseInteractions != null)
                        baseInteractions._onCloseAction?.Invoke();

                    Plugin.Instance?.Session?.OpenForWeapon(__instance, weapon);
                }),
                Plugin.Instance?.ContextMenuIcon,
                null,
                null);
        }
    }

    internal sealed class WeaponModdingCreateModSlotViewsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(ItemObserveScreen<WeaponModdingScreen.WeaponModdingScreenController, WeaponModdingScreen>),
                nameof(ItemObserveScreen<WeaponModdingScreen.WeaponModdingScreenController, WeaponModdingScreen>.CreateModSlotViews));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            PreviewSession session = Plugin.Instance?.Session;
            return session == null || !session.ShouldHideModSlots();
        }
    }

    internal sealed class WeaponModdingClosePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(ItemObserveScreen<WeaponModdingScreen.WeaponModdingScreenController, WeaponModdingScreen>),
                nameof(ItemObserveScreen<WeaponModdingScreen.WeaponModdingScreenController, WeaponModdingScreen>.Close));
        }

        [PatchPrefix]
        private static void Prefix()
        {
            Plugin.Instance?.Session?.Close();
        }
    }

    internal sealed class WeaponPreviewSetupPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            Type nested = typeof(WeaponPreview.__c__DisplayClass23_0);
            MethodInfo exact = AccessTools.Method(nested, "Method_Internal_Void_Token_IEasyBundle_0");
            if (exact != null)
                return exact;

            foreach (MethodInfo m in nested.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length == 1 && ps[0].ParameterType.Name.IndexOf("Token", StringComparison.Ordinal) >= 0)
                    return m;
            }
            return null;
        }

        [PatchPostfix]
        private static void Postfix(WeaponPreview.__c__DisplayClass23_0 __instance)
        {
            PreviewSession session = Plugin.Instance?.Session;
            WeaponPreview preview = __instance?.__4__this;
            if (session == null || !session.IsWaitingForPreview || preview == null)
                return;

            Item currentItem = preview._currentItem;
            GameObject originalObj = preview._originalObject;
            GameObject stockLights = preview._weaponPreviewLights;
            if (session.TryAcceptPreview(currentItem, originalObj, preview.Rotator, preview.WeaponPreviewCamera, stockLights))
                Plugin.Instance?.Materials?.ApplyToWeaponObject(originalObj, session.CurrentWeapon, isPreview: true);
        }
    }

    internal sealed class WeaponPreviewRotatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(WeaponPreview), nameof(WeaponPreview.Rotate));
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            PreviewSession session = Plugin.Instance?.Session;
            return session == null || !(session.IsOpen && (session.IsPointerOverUI || session.IsPickModeActive));
        }
    }

    internal sealed class WeaponPreviewZoomPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(WeaponPreview), nameof(WeaponPreview.Zoom), new[] { typeof(float) });
        }

        [PatchPrefix]
        private static bool Prefix()
        {
            PreviewSession session = Plugin.Instance?.Session;
            return session == null || !(session.IsOpen && (session.IsPointerOverUI || session.IsPickModeActive));
        }
    }

    internal sealed class CursorVisibilityPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ClientApplicationInitOperation), nameof(ClientApplicationInitOperation.CursorVisibilityChangedHandler));
        }

        [PatchPrefix]
        private static bool Prefix(bool isCursorVisible)
        {
            PreviewSession session = Plugin.Instance?.Session;
            if (session != null && session.IsOpen && !isCursorVisible)
                return false;

            return true;
        }
    }

    internal sealed class ObjectsFactoryCreateItemAsyncPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(ObjectsFactory),
                nameof(ObjectsFactory.CreateItemAsync),
                new[] { typeof(Item), typeof(ECameraType), typeof(IPlayer), typeof(bool), typeof(YieldDelegate), typeof(Il2CppSystem.Threading.CancellationToken) });
        }

        [PatchPostfix]
        private static void Postfix(ref Il2CppSystem.Threading.Tasks.Task<GameObject> __result, Item item)
        {
            Weapon weapon = Il2CppCast.TryAs<Weapon>(item);
            if (__result == null || weapon == null)
                return;

            __result = WrapCreateItemAsync(__result, weapon).ToIl2Cpp();
        }

        private static async Task<GameObject> WrapCreateItemAsync(Il2CppSystem.Threading.Tasks.Task<GameObject> innerTask, Weapon weapon)
        {
            GameObject go = await innerTask.AsManaged();
            if (go != null)
            {
                try
                {
                    Plugin.Instance?.Materials?.ApplyToWeaponObject(go, weapon);
                }
                catch (Exception ex)
                {
                    Plugin.Instance?.LogWarning($"Failed to apply camo on CreateItemAsync for '{weapon.Id}': {ex.Message}");
                }
            }
            return go;
        }
    }

    internal sealed class FirearmsSetupModPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Firearms), nameof(Firearms.SetupMod), new[] { typeof(Slot), typeof(GameObject) });
        }

        [PatchPostfix]
        private static void Postfix(Firearms __instance, Slot slot, GameObject modObject)
        {
            Plugin.Instance?.Materials?.OnSetupMod(__instance, slot, modObject);
        }
    }

    internal sealed class FirearmsRemoveModPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Firearms), nameof(Firearms.RemoveMod), new[] { typeof(Slot) });
        }

        [PatchPrefix]
        private static void Prefix(Firearms __instance, Slot slot)
        {
            Plugin.Instance?.Materials?.OnRemoveMod(__instance, slot);
        }

        [PatchPostfix]
        private static void Postfix(Firearms __instance, Slot slot)
        {
            Plugin.Instance?.Materials?.OnAfterRemoveMod(__instance, slot);
        }
    }

    internal sealed class AssetPoolObjectReturnToPoolPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(AssetPoolObject), nameof(AssetPoolObject.ReturnToPool), Type.EmptyTypes);
        }

        [PatchPrefix]
        private static void Prefix(AssetPoolObject __instance)
        {
            Plugin.Instance?.Materials?.OnPoolObjectReleased(__instance);
        }
    }

    internal sealed class AssetPoolObjectOnDestroyPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(AssetPoolObject), "OnDestroy", Type.EmptyTypes);
        }

        [PatchPrefix]
        private static void Prefix(AssetPoolObject __instance)
        {
            Plugin.Instance?.Materials?.OnPoolObjectReleased(__instance);
        }
    }

    internal sealed class ItemExtensionsCloneItemPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(ItemExtensions),
                nameof(ItemExtensions.CloneItemInternal),
                generics: new[] { typeof(Item) });
        }

        [PatchPostfix]
        private static void Postfix(Item __result, Item originalItem)
        {
            if (__result != null && Il2CppCast.Is<Weapon>(originalItem))
                Plugin.Instance?.Materials?.RegisterClonedItem(__result.Id, originalItem.Id);
        }
    }

    internal sealed class HotObjectSetTemperaturePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(HotObject), nameof(HotObject.SetTemperatureToRenderer), new[] { typeof(float), typeof(bool) });
        }

        [PatchPrefix]
        private static bool Prefix(HotObject __instance)
        {
            return !(Plugin.Instance?.Materials?.IsPatchedRenderer(__instance?._renderer) ?? false);
        }
    }

    internal sealed class RainCondensatorOnEnablePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(RainCondensator), "OnEnable", Type.EmptyTypes);
        }

        [PatchPrefix]
        private static bool Prefix(RainCondensator __instance)
        {
            return !(Plugin.Instance?.Materials?.IsPatchedRenderer(__instance?._renderer) ?? false);
        }
    }

    internal sealed class RainCondensatorUpdateValuesPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(RainCondensator), nameof(RainCondensator.UpdateValues), Type.EmptyTypes);
        }

        [PatchPrefix]
        private static bool Prefix(RainCondensator __instance)
        {
            return !(Plugin.Instance?.Materials?.IsPatchedRenderer(__instance?._renderer) ?? false);
        }
    }

    internal sealed class RainCondensatorOnDisablePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(RainCondensator), "OnDisable", Type.EmptyTypes);
        }

        [PatchPrefix]
        private static bool Prefix(RainCondensator __instance)
        {
            return !(Plugin.Instance?.Materials?.IsPatchedRenderer(__instance?._renderer) ?? false);
        }
    }

    internal static class IconHashHelper
    {
        public static void MixWeaponCamoHash(Item item, ref int hash)
        {
            Weapon weapon = Il2CppCast.TryAs<Weapon>(item);
            if (weapon == null)
                return;

            Plugin plugin = Plugin.Instance;
            if (plugin?.Materials == null || plugin.Store == null || plugin.Catalog == null)
                return;

            string weaponId = plugin.Materials.ResolveOriginalWeaponId(item.Id);
            int mix = plugin.Store.ComputeIconHashMix(weaponId, plugin.Catalog.ReloadGeneration);
            if (mix != 0)
            {
                WeaponCamoAssignment assignment = plugin.Store.Get(weaponId);
                int tplMix = plugin.TemplateLayers != null ? plugin.TemplateLayers.ComputeWeaponHashMix(weapon, assignment?.PresetId) : 0;
                if (tplMix != 0)
                    mix = unchecked(mix * 397 ^ tplMix);

                hash = unchecked(hash * 397 ^ mix);
            }
        }
    }

    internal sealed class IconsHashGetItemHashPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(IconsHash), nameof(IconsHash.GetItemHash), new[] { typeof(Item) });
        }

        [PatchPostfix]
        private static void Postfix(Item item, ref int __result)
        {
            IconHashHelper.MixWeaponCamoHash(item, ref __result);
        }
    }

    internal sealed class IconsHashHashForItemPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(IconsHash), nameof(IconsHash.HashForItem), new[] { typeof(Item) });
        }

        [PatchPostfix]
        private static void Postfix(Item item, ref int __result)
        {
            IconHashHelper.MixWeaponCamoHash(item, ref __result);
        }
    }

    internal sealed class ShaderReplacerReplacePatch : ModulePatch
    {
        private const string MasteryShaderPrefix = "MasteryCamo/";
        private const string FallbackIconShaderName = "p0/Reflective/Bumped Specular SMap_Icon";

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ShaderReplacer), nameof(ShaderReplacer.Replace), new[] { typeof(GameObject) });
        }

        [PatchPrefix]
        private static bool Prefix(ShaderReplacer __instance, GameObject model)
        {
            if (model == null || __instance == null || __instance._replacedShaders == null)
                return true;

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            bool hasUber = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                    continue;

                Material[] shared = r.sharedMaterials;
                if (shared == null)
                    continue;

                for (int j = 0; j < shared.Length; j++)
                {
                    Material m = shared[j];
                    if (m != null && m.shader != null && m.shader.name.StartsWith(MasteryShaderPrefix, StringComparison.Ordinal))
                    {
                        hasUber = true;
                        break;
                    }
                }

                if (hasUber)
                    break;
            }

            if (!hasUber)
                return true;

            __instance._replacedShaders.Clear();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled)
                    continue;

                Material[] shared = r.sharedMaterials;
                if (shared == null || shared.Length == 0)
                    continue;

                bool rendererHasUber = false;
                bool needsReplacement = false;
                for (int j = 0; j < shared.Length; j++)
                {
                    Material m = shared[j];
                    if (m == null || m.shader == null)
                        continue;

                    string shaderName = m.shader.name;
                    if (shaderName.StartsWith(MasteryShaderPrefix, StringComparison.Ordinal))
                    {
                        rendererHasUber = true;
                        break;
                    }

                    if (!string.Equals(shaderName, "Diffuse", StringComparison.Ordinal) &&
                        !string.Equals(shaderName, "Standard", StringComparison.Ordinal) &&
                        !shaderName.Contains("_Icon"))
                    {
                        needsReplacement = true;
                    }
                }

                if (rendererHasUber || !needsReplacement)
                    continue;

                Material[] mats = r.materials;
                for (int j = 0; j < mats.Length; j++)
                {
                    Material m = mats[j];
                    if (m == null || m.shader == null)
                        continue;

                    Shader origShader = m.shader;
                    string shaderName = origShader.name;
                    if (string.Equals(shaderName, "Diffuse", StringComparison.Ordinal) ||
                        string.Equals(shaderName, "Standard", StringComparison.Ordinal) ||
                        shaderName.Contains("_Icon"))
                        continue;

                    Shader iconShader = ShadersFinder.Find(shaderName + "_Icon") ?? ShadersFinder.Find(FallbackIconShaderName);
                    if (iconShader == null)
                        continue;

                    __instance._replacedShaders.Add(new ShaderReplacer.MaterialPath
                    {
                        Renderer = r,
                        MaterialIndex = j,
                        OriginalShader = origShader
                    });
                    m.shader = iconShader;
                }
            }

            return false;
        }
    }

    internal sealed class GameWorldOnGameStartedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted), Type.EmptyTypes);
        }

        [PatchPostfix]
        private static void Postfix()
        {
            Plugin.Instance?.Killstreaks?.ResetRaid();
            Plugin.Instance?.Materials?.SyncRaidLightingState();
        }
    }

    internal sealed class GameWorldDisposePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.Dispose), Type.EmptyTypes);
        }

        [PatchPrefix]
        private static void Prefix(GameWorld __instance)
        {
            Plugin.Instance?.Killstreaks?.ResetRaid();
            Plugin.Instance?.ProgressionStore?.FlushToServer();
            Plugin.Instance?.BotCamos?.PromoteExtractedWeapons(__instance?.MainPlayer);
            Plugin.Instance?.Store?.ClearEphemeral();
            Plugin.Instance?.Store?.SyncFromServer(force: false);
        }
    }

    internal sealed class PlayerInitBotCamoPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.Init));
        }

        [PatchPrefix]
        private static void Prefix(Profile profile, bool aiControlled)
        {
            if (aiControlled && profile != null)
                Plugin.Instance?.BotCamos?.TryAssignForBot(profile);
        }
    }

    internal sealed class PlayerOnGameSessionEndPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(Player),
                nameof(Player.OnGameSessionEnd),
                new[] { typeof(ExitStatus), typeof(float), typeof(string), typeof(string) });
        }

        [PatchPrefix]
        private static void Prefix(Player __instance, ExitStatus exitStatus)
        {
            if (__instance == null || !__instance.IsYourPlayer)
                return;

            Plugin.Instance?.ProgressionStore?.FlushToServer();

            if (exitStatus == ExitStatus.Survived ||
                exitStatus == ExitStatus.Runner ||
                exitStatus == ExitStatus.Transit)
            {
                Plugin.Instance?.BotCamos?.PromoteExtractedWeapons(__instance, skipAliveCheck: true);
            }
        }
    }

    internal sealed class PlayerOnBeenKilledByAggressorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(Player),
                nameof(Player.OnBeenKilledByAggressor),
                new[] { typeof(IPlayer), typeof(DamageInfo), typeof(EBodyPart), typeof(EDamageType) });
        }

        [PatchPostfix]
        private static void Postfix(Player __instance, IPlayer aggressor, DamageInfo damageInfo, EBodyPart bodyPart)
        {
            if (aggressor == null || !aggressor.IsYourPlayer || (__instance != null && string.Equals(__instance.ProfileId, aggressor.ProfileId, StringComparison.Ordinal)))
                return;

            Plugin.Instance?.Killstreaks?.OnLocalPlayerKill(damageInfo.Weapon);
            Plugin.Instance?.ProgressionStore?.RecordKill(__instance, damageInfo.Weapon, bodyPart);
        }
    }

    internal sealed class ChatScreenShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EFT.UI.Chat.ChatScreen), nameof(EFT.UI.Chat.ChatScreen.Show));
        }

        [PatchPrefix]
        private static void Prefix()
        {
            Plugin.Instance?.Store?.SyncFromServer(force: false);
        }
    }

    internal sealed class TransferItemsScreenShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(TransferItemsScreen),
                nameof(TransferItemsScreen.Show),
                new[] { typeof(TransferItemsScreen.TransferItemsScreenController) });
        }

        [PatchPrefix]
        private static void Prefix()
        {
            Plugin.Instance?.Store?.SyncFromServer(force: true);
        }
    }

    internal sealed class TasksScreenShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(TasksScreen),
                nameof(TasksScreen.Show),
                new[]
                {
                    typeof(InventoryController),
                    typeof(EFT.Quests.QuestController),
                    typeof(IEftSession),
                    typeof(EFT.Notes.NotesManager),
                    typeof(InventoryScreen.InventoryScreenController),
                    typeof(ItemContext)
                });
        }

        [PatchPostfix]
        private static void Postfix(TasksScreen __instance, IEftSession session)
        {
            TasksChallengesManager.OnTasksScreenShow(__instance, session);
        }
    }

    internal sealed class TasksScreenShowCurrentTabPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(TasksScreen), nameof(TasksScreen.ShowCurrentTab), Type.EmptyTypes);
        }

        [PatchPrefix]
        private static void Prefix(TasksScreen __instance)
        {
            TasksChallengesManager.OnShowCurrentTabPrefix(__instance);
        }

        [PatchPostfix]
        private static void Postfix(TasksScreen __instance)
        {
            TasksChallengesManager.OnShowCurrentTabPostfix(__instance);
        }
    }

    internal sealed class TasksScreenShowMainQuestsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(TasksScreen), nameof(TasksScreen.ShowMainQuests), new[] { typeof(bool) });
        }

        [PatchPrefix]
        private static bool Prefix(TasksScreen __instance, ref bool forced)
        {
            return TasksChallengesManager.OnVanillaSubTabPrefix(__instance, ref forced, restoreSearchBar: false);
        }
    }

    internal sealed class TasksScreenShowSideQuestsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(TasksScreen), nameof(TasksScreen.ShowSideQuests), new[] { typeof(bool) });
        }

        [PatchPrefix]
        private static bool Prefix(TasksScreen __instance, ref bool forced)
        {
            return TasksChallengesManager.OnVanillaSubTabPrefix(__instance, ref forced, restoreSearchBar: true);
        }
    }

    internal sealed class TasksScreenShowDailyQuestsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(TasksScreen), nameof(TasksScreen.ShowDailyQuests), new[] { typeof(bool) });
        }

        [PatchPrefix]
        private static bool Prefix(TasksScreen __instance, ref bool forced)
        {
            return TasksChallengesManager.OnVanillaSubTabPrefix(__instance, ref forced, restoreSearchBar: true);
        }
    }
}
