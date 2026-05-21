using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;

namespace PresetMod.Data;

public static class PresetPersistence
{
    public static List<LogisticsPreset> Presets = new List<LogisticsPreset>();

    private static string GetPath(string saveName)
    {
        var dir = Path.Combine(Application.dataPath, "..", "BepInEx", "saves", saveName);
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "PresetData.json");
    }

    public static void Save(string saveName)
    {
        var json = JsonConvert.SerializeObject(Presets, Formatting.Indented);
        File.WriteAllText(GetPath(saveName), json);
    }

    public static void Load(string saveName)
    {
        var path = GetPath(saveName);
        if (!File.Exists(path)) return;
        var json = File.ReadAllText(path);
        Presets = JsonConvert.DeserializeObject<List<LogisticsPreset>>(json) ?? new List<LogisticsPreset>();
    }
}
