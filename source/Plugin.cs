using BepInEx;
using HarmonyLib;

namespace PresetMod;

[BepInPlugin("com.presetmod", "Cargo Presets", "1.0.0")]
public class Plugin : BaseUnityPlugin
{
    public static Plugin Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        Harmony.CreateAndPatchAll(typeof(Plugin).Assembly, "com.presetmod");
    }
}
