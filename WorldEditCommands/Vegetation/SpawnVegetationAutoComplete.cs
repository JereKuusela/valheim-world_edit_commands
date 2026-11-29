using System;
using System.Collections.Generic;
using System.Linq;
using ServerDevcommands;
namespace WorldEditCommands;

public class SpawnVegetationAutoComplete
{
  public List<string> NamedParameters = [
    "radius",
    "rect",
    "angle",
    "from",
    "refPlayer",
    "seed",
    "density",
    "biome",
    "check",
    "nocheck",
    "type",
    "id",
    "ignore",
    "preset"
  ];
  public SpawnVegetationAutoComplete()
  {
    NamedParameters.Sort();
    List<string> checks = [.. SpawnVegetationParameters.CheckNames];
    AutoComplete.Register(SpawnVegetationCommand.Name, index => NamedParameters, new() {
      {
        "radius",
        index => index == 0 ? ParameterInfo.Create("radius=<color=yellow>number</color>", "Radius of the area. A range like 5-20 makes a ring. Default is 10 meters.") : ParameterInfo.None
      },
      {
        "rect",
        index => {
          if (index == 0) return ParameterInfo.Create("rect=<color=yellow>size</color> or rect=<color=yellow>width</color>,depth", "Rectangle area (half sizes). Ranges make a frame.");
          if (index == 1) return ParameterInfo.Create("rect=width,<color=yellow>depth</color>", "Rectangle area (half sizes).");
          return ParameterInfo.None;
        }
      },
      {
        "angle",
        index => index == 0 ? ParameterInfo.Create("angle=<color=yellow>degrees</color>", "Direction of the rectangle when used with <color=yellow>rect</color>.") : ParameterInfo.None
      },
      {
        "from",
        index => ParameterInfo.XZY("from", "Overrides the player position", index)
      },
      {
        "refPlayer",
        index => index == 0 ? ParameterInfo.PlayerNames : ParameterInfo.None
      },
      {
        "seed",
        index => index == 0 ? ParameterInfo.Create("seed=<color=yellow>integer / world</color>", "Gives repeatable results. World uses the game's seed. Also ignores existing objects, like an empty area. Default is random.") : ParameterInfo.None
      },
      {
        "density",
        index => index == 0 ? ParameterInfo.Create("density=<color=yellow>number</color>", "Multiplier for the amount of vegetation. Default is 1 (same as the game).") : ParameterInfo.None
      },
      {
        "biome",
        index => [.. Enum.GetNames(typeof(Heightmap.Biome)).Where(name => name != "None" && name != "BiomesMax")]
      },
      {
        "check",
        index => checks
      },
      {
        "nocheck",
        index => checks
      },
      {
        "id",
        index => GetIds()
      },
      {
        "ignore",
        index => GetIds()
      },
      {
        "type",
        index => ParameterInfo.Components
      },
      {
        "preset",
        index => VegetationPresets.Names
      },
    });
  }

  private static List<string> GetIds()
  {
    var zs = ZoneSystem.instance;
    if (zs == null) return ParameterInfo.None;
    return [.. zs.m_vegetation.Where(veg => veg.m_prefab).SelectMany(veg => new[] { veg.m_prefab.name, veg.m_name }).Distinct().OrderBy(name => name)];
  }
}
