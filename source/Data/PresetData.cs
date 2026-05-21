using System.Collections.Generic;

namespace PresetMod.Data;

public class LogisticsPreset
{
    public string name;
    public List<PresetCargoEntry> resources = new List<PresetCargoEntry>();
    public List<PresetCargoEntry> orbitResources = new List<PresetCargoEntry>();
    public List<PresetCargoEntry> gravityAssistResources = new List<PresetCargoEntry>();
    public List<PresetModuleEntry> modules = new List<PresetModuleEntry>();
}

public class PresetCargoEntry
{
    public string resourceDefId;
    public double amount;
}

public class PresetModuleEntry
{
    public string moduleDescriptorId;
}
