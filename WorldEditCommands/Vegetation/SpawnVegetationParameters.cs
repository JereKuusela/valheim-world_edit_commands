using System;
using System.Collections.Generic;
using System.Linq;
using ServerDevcommands;
using UnityEngine;
namespace WorldEditCommands;

public class SpawnVegetationParameters
{
  public static readonly string[] CheckNames = [
    "altbiome", "block", "biome", "altitude", "vegetation", "ocean",
    "tilt", "terrain", "distance", "forest", "surround", "clear"
  ];
  public string[] Include = [];
  public string[] Exclude = [];
  public Vector3 From = Vector3.zero;
  public Range<float>? Radius;
  public Range<float>? Width;
  public Range<float>? Depth;
  public float Angle = 0f;
  public int Seed = UnityEngine.Random.Range(0, 99999);
  public bool SeedGiven = false;
  public float Density = 1f;
  public Heightmap.Biome? Biome;
  public HashSet<string> Components = [];
  public HashSet<string> Checks = [.. CheckNames];
  public List<(ZoneSystem.ZoneVegetation Veg, int Hash)> Vegetation = [];

  public SpawnVegetationParameters(Terminal.ConsoleEventArgs args)
  {
    if (Player.m_localPlayer)
      From = Player.m_localPlayer.transform.position;
    List<string>? only = null;
    List<string> exclude = [];
    string[] presets = [];
    var all = args.Args;
    for (var i = 1; i < all.Length; i++)
    {
      var split = all[i].Split(['='], 2);
      var name = split[0].ToLower();
      if (split.Length < 2) continue;
      var value = split[1].Trim();
      if (name == "id")
        Include = Parse.Split(value);
      if (name == "ignore")
        Exclude = Parse.Split(value);
      if (name == "preset")
        presets = Parse.Split(value);
      if (name == "radius" || name == "range" || name == "circle")
        Radius = Parse.FloatRange(value);
      if (name == "rect")
      {
        var size = Parse.ScaleRange(value);
        Width = new(size.Min.x, size.Max.x);
        Depth = new(size.Min.z, size.Max.z);
      }
      if (name == "angle")
        Angle = Parse.Float(value, 0f) * Mathf.PI / 180f;
      if (name == "from" || name == "refpos")
        From = Parse.VectorXZY(value.Split(','), From);
      if (name == "refplayer")
      {
        var player = Helper.FindPlayer(value);
        if (player.m_characterID.IsNone())
          throw new InvalidOperationException("Unable to find the player.");
        if (!player.m_publicPosition)
          throw new InvalidOperationException("Player doesn't have a public position.");
        From = player.m_position;
      }
      if (name == "seed")
      {
        SeedGiven = true;
        Seed = value.ToLower() == "world" ? WorldGenerator.instance.GetSeed() : Parse.Int(value, 0);
      }
      if (name == "type")
        foreach (var type in Parse.Split(value))
        {
          var lower = type.ToLower();
          Components.Add(lower == "structure" ? "WearNTear" : lower == "creature" ? "Humanoid" : type);
        }
      if (name == "density")
        Density = Mathf.Max(0f, Parse.Float(value, 1f));
      if (name == "biome")
        Biome = ParseBiome(value);
      if (name == "check")
        only = [.. Parse.Split(value).Select(Validate)];
      if (name == "nocheck")
        exclude = [.. Parse.Split(value).Select(Validate)];
    }
    if (only != null) Checks = [.. only];
    foreach (var check in exclude) Checks.Remove(check);
    if (Width != null && Radius != null)
      throw new InvalidOperationException("<color=yellow>radius</color> and <color=yellow>rect</color> can't be used together.");
    Vegetation = presets.Length > 0 ? VegetationPresets.Resolve(presets)
      : [.. ZoneSystem.instance.m_vegetation.Where(veg => veg.m_prefab).Select(veg => (veg, veg.m_prefab.name.GetStableHashCode()))];
  }

  // Largest distance from the center, used to find the zones.
  public float Reach => Width != null && Depth != null ? Mathf.Sqrt(Width.Max * Width.Max + Depth.Max * Depth.Max) : Radius?.Max ?? 10f;

  public bool Contains(Vector3 p)
  {
    if (Width != null && Depth != null)
      return AreaShape.InRect(From, p, Angle, Width, Depth);
    return Helper.Within(Radius ?? new(10f, 10f), Utils.DistanceXZ(p, From));
  }

  public static Heightmap.Biome ParseBiome(string value)
  {
    var biomes = Heightmap.Biome.None;
    foreach (var item in Parse.Split(value))
    {
      if (!Enum.TryParse<Heightmap.Biome>(item, true, out var biome))
        throw new InvalidOperationException($"Unknown biome <color=yellow>{item}</color>.");
      biomes |= biome;
    }
    return biomes;
  }

  private static string Validate(string name)
  {
    var lower = name.ToLower();
    if (!CheckNames.Contains(lower))
      throw new InvalidOperationException($"Unknown check <color=yellow>{name}</color>. Valid: {string.Join(", ", CheckNames)}.");
    return lower;
  }
}
