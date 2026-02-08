using System;
using System.Collections.Generic;

namespace MegaBonkPlusMod.Models;

public class PresetListItemViewModel
{
    public string name { get; set; }
    public string fileName { get; set; }
    public DateTime lastModified { get; set; }
    public int weaponCount { get; set; }
    public int tomeCount { get; set; }
}

public class PresetDataViewModel
{
    public List<PresetWeaponData> weapons { get; set; } = new();
    public List<PresetTomeData> tomes { get; set; } = new();
}

public class PresetWeaponData
{
    public string eWeapon { get; set; }
    public int level { get; set; }
    public List<PresetStatData> stats { get; set; } = new();
}

public class PresetTomeData
{
    public string eTome { get; set; }
    public int level { get; set; }
    public List<PresetStatData> stats { get; set; } = new();
}

public class PresetStatData
{
    public string statType { get; set; }
    public float value { get; set; }
}
