using HarmonyLib;
using Manager;
using PresetMod.Data;
using PresetMod.Logging;

namespace PresetMod;

[HarmonyPatch]
internal static class SaveLoadBridge
{
    [HarmonyPatch(typeof(LoadSaveManager), "SaveToFile", new[] { typeof(string) })]
    [HarmonyPostfix]
    private static void SavePostfix(string saveName)
    {
        PresetLogger.Init(saveName);
        PresetPersistence.Save(saveName);
    }

    [HarmonyPatch(typeof(LoadSaveManager), "ExtractAllFromSaveData")]
    [HarmonyPostfix]
    private static void LoadPostfix()
    {
        var saveName = SerializedMonoBehaviourSingleton<LoadSaveManager>.Instance?.LastSaveName;
        if (!string.IsNullOrEmpty(saveName))
        {
            PresetLogger.Init(saveName);
            PresetPersistence.Load(saveName);
        }
    }
}
