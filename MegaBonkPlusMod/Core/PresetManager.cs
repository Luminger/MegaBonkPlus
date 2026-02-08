using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using BepInEx;
using BonkersLib.Core;
using MegaBonkPlusMod.Models;
using MegaBonkPlusMod.Utils;

namespace MegaBonkPlusMod.Core
{
    public static class PresetManager
    {
        private static string _presetsFolder;

        static PresetManager()
        {
            _presetsFolder = Path.Combine(Paths.ConfigPath, "LoadoutPresets");
            if (!Directory.Exists(_presetsFolder))
            {
                Directory.CreateDirectory(_presetsFolder);
                ModLogger.LogInfo($"Created LoadoutPresets folder at: {_presetsFolder}");
            }
        }

        public static List<PresetListItemViewModel> GetAllPresets()
        {
            var presets = new List<PresetListItemViewModel>();
            
            if (!Directory.Exists(_presetsFolder))
                return presets;

            var files = Directory.GetFiles(_presetsFolder, "*.json");
            
            foreach (var filePath in files)
            {
                try
                {
                    var fileName = Path.GetFileName(filePath);
                    var presetName = Path.GetFileNameWithoutExtension(fileName);
                    var fileInfo = new FileInfo(filePath);
                    
                    var json = File.ReadAllText(filePath);
                    var preset = JsonSerializer.Deserialize<PresetDataViewModel>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    presets.Add(new PresetListItemViewModel
                    {
                        name = presetName,
                        fileName = fileName,
                        lastModified = fileInfo.LastWriteTime,
                        weaponCount = preset?.weapons?.Count ?? 0,
                        tomeCount = preset?.tomes?.Count ?? 0
                    });
                }
                catch (Exception ex)
                {
                    ModLogger.LogWarning($"Failed to read preset {filePath}: {ex.Message}");
                }
            }

            return presets.OrderByDescending(p => p.lastModified).ToList();
        }

        public static PresetDataViewModel LoadPreset(string presetName)
        {
            var filePath = GetPresetPath(presetName);
            
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Preset '{presetName}' not found");

            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<PresetDataViewModel>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }

        public static void SavePreset(string presetName, PresetDataViewModel preset)
        {
            var filePath = GetPresetPath(presetName);
            
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var json = JsonSerializer.Serialize(preset, options);
            File.WriteAllText(filePath, json);
            
            ModLogger.LogInfo($"Saved preset: {presetName}");
        }

        public static void DeletePreset(string presetName)
        {
            var filePath = GetPresetPath(presetName);
            
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                ModLogger.LogInfo($"Deleted preset: {presetName}");
            }
        }

        public static PresetDataViewModel CaptureCurrentLoadout()
        {
            if (!BonkersAPI.Game.IsInGame)
                throw new InvalidOperationException("Cannot capture loadout: Not in game");

            var preset = new PresetDataViewModel();

            // Capture weapons
            var weaponService = BonkersAPI.Weapon;
            if (weaponService?.CurrentWeapons != null)
            {
                foreach (var kvp in weaponService.CurrentWeapons)
                {
                    var eWeapon = kvp.Key;
                    var weaponBase = kvp.Value;
                    
                    var weaponData = new PresetWeaponData
                    {
                        eWeapon = eWeapon.ToString(),
                        level = weaponBase.level,
                        stats = new List<PresetStatData>()
                    };

                    // Capture weapon stats
                    if (weaponBase.statUpgradeManager?.statHolder?.stats != null)
                    {
                        foreach (var stat in weaponBase.statUpgradeManager.statHolder.stats)
                        {
                            weaponData.stats.Add(new PresetStatData
                            {
                                statType = stat.statType.ToString(),
                                value = stat.GetValue()
                            });
                        }
                    }

                    preset.weapons.Add(weaponData);
                }
            }

            // Capture tomes
            var tomeService = BonkersAPI.Tome;
            if (tomeService?.CurrentTomes != null)
            {
                foreach (var kvp in tomeService.CurrentTomes)
                {
                    var eTome = kvp.Key;
                    var tomeBase = kvp.Value;
                    
                    var tomeData = new PresetTomeData
                    {
                        eTome = eTome.ToString(),
                        level = tomeBase.level,
                        stats = new List<PresetStatData>()
                    };

                    // Capture tome stats
                    if (tomeBase.statUpgradeManager?.statHolder?.stats != null)
                    {
                        foreach (var stat in tomeBase.statUpgradeManager.statHolder.stats)
                        {
                            tomeData.stats.Add(new PresetStatData
                            {
                                statType = stat.statType.ToString(),
                                value = stat.GetValue()
                            });
                        }
                    }

                    preset.tomes.Add(tomeData);
                }
            }

            return preset;
        }

        public static void ApplyPreset(PresetDataViewModel preset)
        {
            if (!BonkersAPI.Game.IsInGame)
                throw new InvalidOperationException("Cannot apply preset: Not in game");

            // Clear current loadout
            BonkersAPI.Weapon.ClearAllWeapons();
            BonkersAPI.Tome.ClearAllTomes();

            // Apply weapons
            foreach (var weaponData in preset.weapons)
            {
                if (!Enum.TryParse<Assets.Scripts.Inventory__Items__Pickups.EWeapon>(weaponData.eWeapon, true, out var eWeapon))
                {
                    ModLogger.LogWarning($"Unknown weapon: {weaponData.eWeapon}");
                    continue;
                }

                // Add weapon
                BonkersAPI.Weapon.AddWeapon(eWeapon);

                // Apply stats
                var weaponBase = BonkersAPI.Weapon.GetWeaponBase(eWeapon);
                if (weaponBase != null && weaponData.stats != null)
                {
                    foreach (var statData in weaponData.stats)
                    {
                        if (Enum.TryParse<Assets.Scripts.Inventory__Items__Pickups.Stats.EStatType>(statData.statType, true, out var statType))
                        {
                            weaponBase.statUpgradeManager?.AddStatValue(statType, statData.value);
                        }
                    }
                }
            }

            // Apply tomes
            foreach (var tomeData in preset.tomes)
            {
                if (!Enum.TryParse<Assets.Scripts._Data.Tomes.ETome>(tomeData.eTome, true, out var eTome))
                {
                    ModLogger.LogWarning($"Unknown tome: {tomeData.eTome}");
                    continue;
                }

                // Add tome
                BonkersAPI.Tome.AddTome(eTome);

                // Apply stats
                var tomeBase = BonkersAPI.Tome.GetTomeBase(eTome);
                if (tomeBase != null && tomeData.stats != null)
                {
                    foreach (var statData in tomeData.stats)
                    {
                        if (Enum.TryParse<Assets.Scripts.Inventory__Items__Pickups.Stats.EStatType>(statData.statType, true, out var statType))
                        {
                            tomeBase.statUpgradeManager?.AddStatValue(statType, statData.value);
                        }
                    }
                }
            }

            ModLogger.LogInfo($"Applied preset with {preset.weapons.Count} weapons and {preset.tomes.Count} tomes");
        }

        private static string GetPresetPath(string presetName)
        {
            // Remove any path separators or invalid characters
            var safeFileName = string.Concat(presetName.Split(Path.GetInvalidFileNameChars()));
            
            // Additional security: ensure the filename doesn't contain path separators
            safeFileName = safeFileName.Replace("/", "").Replace("\\", "");
            
            if (string.IsNullOrWhiteSpace(safeFileName))
            {
                throw new ArgumentException("Invalid preset name");
            }
            
            var filePath = Path.Combine(_presetsFolder, $"{safeFileName}.json");
            
            // Verify the resolved path is within the presets folder
            var fullPath = Path.GetFullPath(filePath);
            var fullPresetsFolder = Path.GetFullPath(_presetsFolder);
            
            if (!fullPath.StartsWith(fullPresetsFolder, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid preset name: path traversal detected");
            }
            
            return filePath;
        }
    }
}
