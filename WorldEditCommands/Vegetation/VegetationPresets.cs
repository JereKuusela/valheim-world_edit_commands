using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using ServerDevcommands;
using Service;
namespace WorldEditCommands;

public class VegetationPresetYaml
{
  public string name = "";
  public List<VegetationEntryYaml> vegetation = [];
}

// Null means the value comes from the base entry (or the game's default).
public class VegetationEntryYaml
{
  public string? @base;
  public string? prefab;
  public string? name;
  public bool? enabled;
  public float? min;
  public float? max;
  public bool? forcePlacement;
  public float? scaleMin;
  public float? scaleMax;
  public float? randTilt;
  public float? chanceToUseGroundTilt;
  public string? biome;
  public string? biomeArea;
  public string? altBiome;
  public bool? blockCheck;
  public bool? snapToStaticSolid;
  public float? minAltitude;
  public float? maxAltitude;
  public float? minVegetation;
  public float? maxVegetation;
  public bool? surroundCheckVegetation;
  public float? surroundCheckDistance;
  public int? surroundCheckLayers;
  public float? surroundBetterThanAverage;
  public float? minOceanDepth;
  public float? maxOceanDepth;
  public float? minTilt;
  public float? maxTilt;
  public float? terrainDeltaRadius;
  public float? maxTerrainDelta;
  public float? minTerrainDelta;
  public bool? snapToWater;
  public float? groundOffset;
  public int? groupSizeMin;
  public int? groupSizeMax;
  public float? groupRadius;
  public float? minDistance;
  public float? maxDistance;
  public bool? inForest;
  public float? forestTresholdMin;
  public float? forestTresholdMax;
}

public class VegetationPresets
{
  private static readonly string GamePath = Path.GetFullPath(Path.Combine("BepInEx", "config", "vegetation"));
  private static readonly string ProfilePath = Path.GetFullPath(Path.Combine(Paths.ConfigPath, "vegetation"));
  private static readonly Dictionary<string, VegetationPresetYaml> Presets = new(StringComparer.OrdinalIgnoreCase);
  public static List<string> Names => [.. Presets.Keys.OrderBy(name => name)];

  public static void Load()
  {
    Presets.Clear();
    void Collect(string file, VegetationPresetYaml preset)
    {
      if (preset.name == "") return;
      if (Presets.ContainsKey(preset.name))
        Log.Warning($"Duplicate vegetation preset: {preset.name} at {file}");
      Presets[preset.name] = preset;
    }
    Yaml.LoadListsFromDirectory<VegetationPresetYaml>(GamePath, "*.yaml", Collect);
    if (ProfilePath != GamePath)
      Yaml.LoadListsFromDirectory<VegetationPresetYaml>(ProfilePath, "*.yaml", Collect);
    Log.Info($"Loaded {Presets.Count} vegetation presets.");
  }

  public static void SetupWatcher()
  {
    if (!Directory.Exists(GamePath))
      Directory.CreateDirectory(GamePath);
    if (!Directory.Exists(ProfilePath))
      Directory.CreateDirectory(ProfilePath);
    Yaml.SetupWatcher(GamePath, "*", Load);
    if (GamePath != ProfilePath)
      Yaml.SetupWatcher(ProfilePath, "*", Load);
  }

  // Resolved on use so that changes to the game's vegetation by other mods are included.
  public static List<(ZoneSystem.ZoneVegetation Veg, int Hash)> Resolve(string[] names)
  {
    List<(ZoneSystem.ZoneVegetation, int)> result = [];
    Dictionary<string, int> occurrences = [];
    foreach (var name in names)
    {
      if (!Presets.TryGetValue(name, out var preset))
        throw new InvalidOperationException($"Unknown preset <color=yellow>{name}</color>.");
      foreach (var entry in preset.vegetation)
      {
        var veg = ToVegetation(entry, preset.name);
        var prefab = veg.m_prefab.name;
        var occurrence = occurrences.TryGetValue(prefab, out var count) ? count : 0;
        occurrences[prefab] = occurrence + 1;
        // Same prefab hash would give identical positions for duplicate entries.
        result.Add((veg, (occurrence == 0 ? prefab : prefab + occurrence).GetStableHashCode()));
      }
    }
    return result;
  }

  private static ZoneSystem.ZoneVegetation ToVegetation(VegetationEntryYaml e, string preset)
  {
    ZoneSystem.ZoneVegetation veg;
    if (e.@base != null)
    {
      var vegs = ZoneSystem.instance.m_vegetation;
      var source = vegs.FirstOrDefault(v => v.m_prefab && string.Equals(v.m_name, e.@base, StringComparison.OrdinalIgnoreCase))
        ?? vegs.FirstOrDefault(v => v.m_prefab && string.Equals(v.m_prefab.name, e.@base, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"Preset {preset}: unknown base vegetation <color=yellow>{e.@base}</color>.");
      veg = source.Clone();
    }
    else
      veg = new() { m_biome = AllBiomes() };
    if (e.prefab != null)
    {
      veg.m_prefab = ZNetScene.instance.GetPrefab(e.prefab)
        ?? throw new InvalidOperationException($"Preset {preset}: unknown prefab <color=yellow>{e.prefab}</color>.");
      if (e.@base == null) veg.m_name = veg.m_prefab.name;
    }
    if (!veg.m_prefab)
      throw new InvalidOperationException($"Preset {preset}: entry is missing <color=yellow>prefab</color> or <color=yellow>base</color>.");
    if (!veg.m_prefab.GetComponent<ZNetView>())
      throw new InvalidOperationException($"Preset {preset}: prefab <color=yellow>{veg.m_prefab.name}</color> is not a networked object.");
    if (e.name != null) veg.m_name = e.name;
    if (e.enabled.HasValue) veg.m_enable = e.enabled.Value;
    if (e.min.HasValue) veg.m_min = e.min.Value;
    if (e.max.HasValue) veg.m_max = e.max.Value;
    if (e.forcePlacement.HasValue) veg.m_forcePlacement = e.forcePlacement.Value;
    if (e.scaleMin.HasValue) veg.m_scaleMin = e.scaleMin.Value;
    if (e.scaleMax.HasValue) veg.m_scaleMax = e.scaleMax.Value;
    if (e.randTilt.HasValue) veg.m_randTilt = e.randTilt.Value;
    if (e.chanceToUseGroundTilt.HasValue) veg.m_chanceToUseGroundTilt = e.chanceToUseGroundTilt.Value;
    if (e.biome != null) veg.m_biome = e.biome == "" ? AllBiomes() : SpawnVegetationParameters.ParseBiome(e.biome);
    if (e.biomeArea != null) veg.m_biomeArea = ParseBiomeArea(e.biomeArea);
    if (e.altBiome != null) veg.AltBiomeParent = e.altBiome == "" ? null : e.altBiome;
    if (e.blockCheck.HasValue) veg.m_blockCheck = e.blockCheck.Value;
    if (e.snapToStaticSolid.HasValue) veg.m_snapToStaticSolid = e.snapToStaticSolid.Value;
    if (e.minAltitude.HasValue) veg.m_minAltitude = e.minAltitude.Value;
    if (e.maxAltitude.HasValue) veg.m_maxAltitude = e.maxAltitude.Value;
    if (e.minVegetation.HasValue) veg.m_minVegetation = e.minVegetation.Value;
    if (e.maxVegetation.HasValue) veg.m_maxVegetation = e.maxVegetation.Value;
    if (e.surroundCheckVegetation.HasValue) veg.m_surroundCheckVegetation = e.surroundCheckVegetation.Value;
    if (e.surroundCheckDistance.HasValue) veg.m_surroundCheckDistance = e.surroundCheckDistance.Value;
    if (e.surroundCheckLayers.HasValue) veg.m_surroundCheckLayers = e.surroundCheckLayers.Value;
    if (e.surroundBetterThanAverage.HasValue) veg.m_surroundBetterThanAverage = e.surroundBetterThanAverage.Value;
    if (e.minOceanDepth.HasValue) veg.m_minOceanDepth = e.minOceanDepth.Value;
    if (e.maxOceanDepth.HasValue) veg.m_maxOceanDepth = e.maxOceanDepth.Value;
    if (e.minTilt.HasValue) veg.m_minTilt = e.minTilt.Value;
    if (e.maxTilt.HasValue) veg.m_maxTilt = e.maxTilt.Value;
    if (e.terrainDeltaRadius.HasValue) veg.m_terrainDeltaRadius = e.terrainDeltaRadius.Value;
    if (e.maxTerrainDelta.HasValue) veg.m_maxTerrainDelta = e.maxTerrainDelta.Value;
    if (e.minTerrainDelta.HasValue) veg.m_minTerrainDelta = e.minTerrainDelta.Value;
    if (e.snapToWater.HasValue) veg.m_snapToWater = e.snapToWater.Value;
    if (e.groundOffset.HasValue) veg.m_groundOffset = e.groundOffset.Value;
    if (e.groupSizeMin.HasValue) veg.m_groupSizeMin = e.groupSizeMin.Value;
    if (e.groupSizeMax.HasValue) veg.m_groupSizeMax = e.groupSizeMax.Value;
    if (e.groupRadius.HasValue) veg.m_groupRadius = e.groupRadius.Value;
    if (e.minDistance.HasValue) veg.m_minDistanceFromCenter = e.minDistance.Value;
    if (e.maxDistance.HasValue) veg.m_maxDistanceFromCenter = e.maxDistance.Value;
    if (e.inForest.HasValue) veg.m_inForest = e.inForest.Value;
    if (e.forestTresholdMin.HasValue) veg.m_forestTresholdMin = e.forestTresholdMin.Value;
    if (e.forestTresholdMax.HasValue) veg.m_forestTresholdMax = e.forestTresholdMax.Value;
    return veg;
  }

  private static Heightmap.Biome AllBiomes()
  {
    var biomes = Heightmap.Biome.None;
    foreach (Heightmap.Biome biome in Enum.GetValues(typeof(Heightmap.Biome)))
      biomes |= biome;
    return biomes;
  }

  private static Heightmap.BiomeArea ParseBiomeArea(string value)
  {
    Heightmap.BiomeArea areas = 0;
    foreach (var item in Parse.Split(value))
    {
      if (!Enum.TryParse<Heightmap.BiomeArea>(item, true, out var area))
        throw new InvalidOperationException($"Unknown biome area <color=yellow>{item}</color>.");
      areas |= area;
    }
    return areas;
  }
}
