using System.IO;

namespace PresetMod.Logging;

public static class PresetLogger
{
    private static string _logPath;

    public static void Init(string saveName)
    {
        _logPath = @"C:\Programs\Steam\steamapps\common\Solar Expanse\BepInEx\PresetMod.log";
    }

    public static void Log(string msg)
    {
        if (_logPath == null) return;
        try
        {
            File.AppendAllText(_logPath, $"{System.DateTime.Now:HH:mm:ss} [LOG] {msg}\n");
        }
        catch { }
    }

    public static void LogWarning(string msg)
    {
        if (_logPath == null) return;
        try
        {
            File.AppendAllText(_logPath, $"{System.DateTime.Now:HH:mm:ss} [WARN] {msg}\n");
        }
        catch { }
    }

    public static void LogError(string msg)
    {
        if (_logPath == null) return;
        try
        {
            File.AppendAllText(_logPath, $"{System.DateTime.Now:HH:mm:ss} [ERROR] {msg}\n");
        }
        catch { }
    }
}
