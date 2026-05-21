using System;
using System.Collections.Generic;
using System.Linq;
using Data.ScriptableObject;
using Game.ObjectInfoDataScripts;
using Game.UI.Windows.Elements.PlanMissionElements;
using HarmonyLib;
using Manager;
using PresetMod.Data;
using PresetMod.Logging;
using PresetMod.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PresetMod.Patches;

[HarmonyPatch(typeof(PMTabCargo), "ActiveTab")]
public static class MissionPlanningPatches
{
    private static readonly Color AccentColor = new Color(0.24f, 0.29f, 0.36f, 0.98f);
    private static readonly Color ConfirmColor = new Color(0.23f, 0.33f, 0.25f, 0.98f);

    [HarmonyPostfix]
    public static void Postfix(PMTabCargo __instance)
    {
        var existing = __instance.transform.Find("PresetButtonsRow");
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);

        var font = FindFont();
        if (font == null) return;

        var row = new GameObject("PresetButtonsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup),
            typeof(Image), typeof(LayoutElement));
        row.transform.SetParent(__instance.transform, false);
        row.transform.SetAsLastSibling();

        var rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0, 0);
        rowRt.anchorMax = new Vector2(1, 0);
        rowRt.pivot = new Vector2(0.5f, 0);
        rowRt.sizeDelta = new Vector2(0, 36);
        var rowLayout = row.GetComponent<LayoutElement>();
        rowLayout.preferredHeight = 36f;
        rowLayout.minHeight = 36f;
        row.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.spacing = 8;
        hlg.padding = new RectOffset(8, 8, 4, 4);

        AddButton(row.transform, "Load Preset", ConfirmColor, () =>
        {
            PresetBrowserUI.Show(__instance.transform, preset => ApplyPreset(preset, __instance));
        }, font);

        AddButton(row.transform, "Save as Preset", AccentColor, () =>
        {
            PresetNamingUI.Show(__instance.transform, name => SaveCurrentAsPreset(__instance, name));
        }, font);
    }

    public static void ApplyPreset(LogisticsPreset preset, PMTabCargo tabCargo)
    {
        var pmWindow = tabCargo.PlanMissionWindow;
        var pmp = pmWindow.PMMissionParameter;

        var cargoAll = pmp.CargoAll ?? new CargoAll();
        cargoAll.listCargo.Clear();
        cargoAll.listCargoToOrbit.Clear();
        cargoAll.listCargoGravityAssists.Clear();

        var resManager = SerializedMonoBehaviourSingleton<AllScriptableObjectManager>.Instance;

        PresetLogger.LogWarning($"Loading preset '{preset.name}': {preset.resources.Count} resources, {preset.orbitResources.Count} orbit, {preset.gravityAssistResources.Count} grav, {preset.modules.Count} modules");

        // Helper to apply a resource entry
        void ApplyResource(PresetCargoEntry entry, bool isOrbit)
        {
            var rd = resManager?.AllResourceDefinitions?.GetByID(entry.resourceDefId);
            if (rd == null)
            {
                PresetLogger.LogWarning($"Resource '{entry.resourceDefId}' not found, skipped");
                return;
            }

            var cargo = new Cargo(cargoAll);
            cargo.resourceType = rd;
            cargo.cargoMass = entry.amount;
            cargo.resourceTypeType = EResourceTypeType.resorces;

            if (isOrbit)
            {
                cargo.objectInfo = pmp.StartHermesCase?.parentObjectInfo ?? pmp.StartHermesCase;
                cargoAll.listCargoToOrbit.Add(cargo);
            }
            else
            {
                cargo.objectInfo = pmp.StartHermesCase;

                // Cap to available stockpile on start planet (vanilla behaviour)
                cargo.objectInfo.GetObjectInfo()
                    .GetObjectInfoData(MonoBehaviourSingleton<GameManager>.Instance.Player)
                    .ChangeCargoToMaxOnPlanet(cargo.CargoAll, cargo);

                cargoAll.listCargo.Add(cargo);
            }
        }

        foreach (var entry in preset.resources) ApplyResource(entry, false);
        foreach (var entry in preset.orbitResources) ApplyResource(entry, true);
        foreach (var entry in preset.gravityAssistResources) ApplyResource(entry, true);

        // Modules
        if (pmp.Start != null)
        {
            var availableModules = pmp.Start.GetAvailableModulesForCargo(pmp.FlyCompany, null);
            foreach (var modEntry in preset.modules)
            {
                var module = availableModules.FirstOrDefault(m =>
                    (m.facilityDescriptor as SpaceModuleDescriptor)?.ID == modEntry.moduleDescriptorId);
                if (module != null)
                {
                    var cargo = new Cargo(cargoAll);
                    cargo.resourceTypeType = EResourceTypeType.modules;
                    cargo.SourceModule = module;
                    cargo.moduleData = module.facilityDescriptor as SpaceModuleDescriptor;
                    cargo.objectInfo = pmp.GetIObjectInfo;

                    if (module.facilityDescriptor is SpaceModuleDescriptor smDesc
                        && smDesc.specialAbilityFacilityNew.HasFlag(ESpecialAbilityFacilityNew.CrewTransport))
                    {
                        cargo.crew = true;
                        cargo.crewValue = (int)smDesc.specialAbilityParameter;
                    }

                    cargoAll.listCargo.Add(cargo);
                }
                else
                {
                    PresetLogger.LogWarning($"Module {modEntry.moduleDescriptorId} not found on {pmp.Start.ObjectName}, skipped");
                }
            }
        }

        // Update UI (also syncs CargoAll to PMMissionParameter via SetDataToResourcesList)
        tabCargo.SetDataResourcesList();
    }

    public static void SaveCurrentAsPreset(PMTabCargo tabCargo, string presetName)
    {
        var pmp = tabCargo.PlanMissionWindow.PMMissionParameter;
        var cargoAll = pmp.CargoAll;
        if (cargoAll == null)
        {
            PresetLogger.LogError("SaveCurrentAsPreset: cargoAll is NULL");
            return;
        }

        var preset = new LogisticsPreset { name = presetName };

        static void SaveCargoTo(List<PresetCargoEntry> list, Cargo cargo)
        {
            list.Add(new PresetCargoEntry
            {
                resourceDefId = cargo.resourceType.ID,
                amount = cargo.cargoMass
            });
        }

        foreach (var cargo in cargoAll.listCargo)
        {
            if (cargo.resourceTypeType == EResourceTypeType.resorces)
                SaveCargoTo(preset.resources, cargo);
            else if (cargo.resourceTypeType == EResourceTypeType.modules)
            {
                var moduleDescriptor = cargo.moduleData as SpaceModuleDescriptor;
                if (moduleDescriptor != null)
                    preset.modules.Add(new PresetModuleEntry { moduleDescriptorId = moduleDescriptor.ID });
            }
        }

        foreach (var cargo in cargoAll.listCargoToOrbit)
        {
            if (cargo.resourceTypeType == EResourceTypeType.resorces)
                SaveCargoTo(preset.orbitResources, cargo);
        }

        foreach (var cargo in cargoAll.listCargoGravityAssists)
        {
            if (cargo.resourceTypeType == EResourceTypeType.resorces)
                SaveCargoTo(preset.gravityAssistResources, cargo);
        }

        // Check for duplicate name
        var existing = PresetPersistence.Presets.FindIndex(p => p.name == presetName);
        if (existing >= 0)
            PresetPersistence.Presets[existing] = preset;
        else
            PresetPersistence.Presets.Add(preset);

        // Save immediately
        var saveName = SerializedMonoBehaviourSingleton<LoadSaveManager>.Instance?.LastSaveName;
        if (!string.IsNullOrEmpty(saveName))
        {
            PresetLogger.LogWarning($"Saving preset '{presetName}': {preset.resources.Count} resources, " +
                $"{preset.modules.Count} modules, listCargo had {cargoAll.listCargo.Count} items " +
                $"(resources={cargoAll.listCargo.Count(c => c.resourceTypeType == EResourceTypeType.resorces)}, " +
                $"modules={cargoAll.listCargo.Count(c => c.resourceTypeType == EResourceTypeType.modules)})");
            PresetPersistence.Save(saveName);
        }
    }

    private static TMP_FontAsset FindFont()
    {
        foreach (var tmp in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
            if (tmp.font != null && tmp.isActiveAndEnabled)
                return tmp.font;
        return null;
    }

    private static void AddButton(Transform parent, string text, Color color, UnityEngine.Events.UnityAction onClick, TMP_FontAsset font)
    {
        var btnGo = new GameObject("Btn_" + text, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnGo.transform.SetParent(parent, false);
        var layout = btnGo.GetComponent<LayoutElement>();
        layout.preferredHeight = 28f;
        layout.preferredWidth = 120f;
        layout.minWidth = 100f;
        btnGo.GetComponent<Image>().color = color;
        var btn = btnGo.GetComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };

        var tmpGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        tmpGo.transform.SetParent(btnGo.transform, false);
        var tmpRt = tmpGo.GetComponent<RectTransform>();
        tmpRt.anchorMin = Vector2.zero;
        tmpRt.anchorMax = Vector2.one;
        tmpRt.offsetMin = new Vector2(4, 1);
        tmpRt.offsetMax = new Vector2(-4, -1);
        var tmp = tmpGo.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.font = font;
        tmp.fontSize = 13;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        btn.onClick.AddListener(onClick);
    }

    [HarmonyPatch(typeof(PMTabCargo), "DeActivateTab")]
    [HarmonyPostfix]
    public static void DeActivateTabPostfix(PMTabCargo __instance)
    {
        var existing = __instance.transform.Find("PresetButtonsRow");
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
    }
}
