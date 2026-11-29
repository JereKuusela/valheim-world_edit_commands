using System;
using System.Collections.Generic;
using System.Linq;
using ServerDevcommands;
using UnityEngine;
namespace WorldEditCommands;

// Copy of ZoneSystem.PlaceVegetation. Keep the random call order identical so that seed=world reproduces the game.
public class SpawnVegetationCommand
{
  public const string Name = "spawn_vegetation";

  private class Context(SpawnVegetationParameters pars)
  {
    public readonly SpawnVegetationParameters Pars = pars;
    public readonly Dictionary<string, int> Rejects = [];
    public readonly List<(GameObject Object, ZDO? Zdo)> Temporary = [];
    public readonly List<float> SurroundSamples = [];
    public HashSet<ZNetView>? Existing;
    public int Placed = 0;
    public int Spawned = 0;
    public int SkippedZones = 0;
    // Separate from UnityEngine.Random so that the game's random sequence stays intact.
    private readonly System.Random chanceRandom = new(pars.Seed);

    public bool Roll() => Pars.Chance >= 1f || chanceRandom.NextDouble() < Pars.Chance;

    public bool Rejected(string check, bool fails)
    {
      if (!fails || !Pars.Checks.Contains(check)) return false;
      Rejects[check] = (Rejects.TryGetValue(check, out var count) ? count : 0) + 1;
      return true;
    }
  }

  private static bool IsMatch(ZoneSystem.ZoneVegetation veg, string id) =>
    Common.Wildcard.Match(veg.m_prefab.name, id, true) || Common.Wildcard.Match(veg.m_name, id, true);

  private static bool Matches(ZoneSystem.ZoneVegetation veg, SpawnVegetationParameters pars)
  {
    if (pars.Include.Length > 0 && !pars.Include.Any(id => IsMatch(veg, id)))
      return false;
    if (pars.Exclude.Any(id => IsMatch(veg, id)))
      return false;
    return pars.Components.Count == 0 || pars.Components.Any(type => veg.m_prefab.GetComponent(type));
  }

  private static bool IsBlocked(Context ctx, Vector3 p)
  {
    var zs = ZoneSystem.instance;
    if (ctx.Existing == null) return zs.IsBlocked(p);
    // Seeded mode simulates an empty area: only things created by the command can block.
    p.y += 2000f;
    foreach (var hit in Physics.RaycastAll(p, Vector3.down, 10000f, zs.m_blockRayMask))
    {
      var view = hit.collider.GetComponentInParent<ZNetView>();
      if (!view || !ctx.Existing.Contains(view)) return true;
    }
    return false;
  }

  private static Vector3 RandomPointInRadius(Vector3 center, float radius)
  {
    var f = UnityEngine.Random.value * Mathf.PI * 2f;
    var distance = UnityEngine.Random.Range(0f, radius);
    return center + new Vector3(Mathf.Sin(f) * distance, 0f, Mathf.Cos(f) * distance);
  }

  private static void PlaceZone(Context ctx, Vector2s zoneID, Heightmap zoneMap, List<(Vector3 Center, float Radius)> clearAreas)
  {
    var pars = ctx.Pars;
    var zs = ZoneSystem.instance;
    var zoneCenterPos = ZoneSystem.GetZonePos(zoneID);
    foreach (var veg in zs.m_vegetation)
    {
      if (!veg.m_enable || !veg.m_prefab) continue;
      if (pars.Checks.Contains("biome") && !(pars.Biome.HasValue ? (veg.m_biome & pars.Biome.Value) != Heightmap.Biome.None : zoneMap.HaveBiome(veg.m_biome))) continue;
      UnityEngine.Random.InitState(pars.Seed + zoneID.x * 4271 + zoneID.y * 9187 + veg.m_prefab.name.GetStableHashCode());
      var count = 1;
      if (veg.m_max < 1f)
      {
        if (UnityEngine.Random.value > veg.m_max) continue;
      }
      else
        count = UnityEngine.Random.Range((int)veg.m_min, (int)veg.m_max + 1);
      var wanted = Matches(veg, pars);
      var hasView = veg.m_prefab.GetComponent<ZNetView>() != null;
      var maxCos = Mathf.Cos(Mathf.PI / 180f * veg.m_maxTilt);
      var minCos = Mathf.Cos(Mathf.PI / 180f * veg.m_minTilt);
      var range = 32f - veg.m_groupRadius;
      ctx.SurroundSamples.Clear();
      var attempts = veg.m_forcePlacement ? count * 50 : count;
      var successes = 0;
      for (var attempt = 0; attempt < attempts; attempt++)
      {
        var point = new Vector3(
          UnityEngine.Random.Range(zoneCenterPos.x - range, zoneCenterPos.x + range), 0f,
          UnityEngine.Random.Range(zoneCenterPos.z - range, zoneCenterPos.z + range));
        var sector = WorldGenerator.instance.GetBiomeSector(point);
        var altBiomeFails = !(veg.AltBiomeParent == null || sector.AltBiomes.Any(x => x.m_name == veg.AltBiomeParent))
          || sector.AltBiomes.Any(x => x.m_blockVegetationNames.Contains(veg.m_name));
        if (ctx.Rejected("altbiome", altBiomeFails)) continue;
        var groupSize = UnityEngine.Random.Range(veg.m_groupSizeMin, veg.m_groupSizeMax + 1);
        var placedAny = false;
        for (var member = 0; member < groupSize; member++)
        {
          var p = member == 0 ? point : RandomPointInRadius(point, veg.m_groupRadius);
          var yaw = (float)UnityEngine.Random.Range(0, 360);
          var scale = UnityEngine.Random.Range(veg.m_scaleMin, veg.m_scaleMax);
          var tiltX = UnityEngine.Random.Range(-veg.m_randTilt, veg.m_randTilt);
          var tiltZ = UnityEngine.Random.Range(-veg.m_randTilt, veg.m_randTilt);
          if (ctx.Rejected("block", veg.m_blockCheck && pars.Checks.Contains("block") && IsBlocked(ctx, p))) continue;
          zs.GetGroundData(ref p, out var normal, out var biome, out var biomeArea, out var hmap);
          if (!hmap) continue;
          if (ctx.Rejected("biome", (veg.m_biome & (pars.Biome ?? biome)) == Heightmap.Biome.None || (veg.m_biomeArea & biomeArea) == 0)) continue;
          if (veg.m_snapToStaticSolid && zs.GetStaticSolidHeight(p, out var height, out var solidNormal))
          {
            p.y = height;
            normal = solidNormal;
          }
          var altitude = p.y - 30f;
          if (ctx.Rejected("altitude", altitude < veg.m_minAltitude || altitude > veg.m_maxAltitude)) continue;
          if (!veg.m_minVegetation.Equals(veg.m_maxVegetation))
          {
            var mask = hmap.GetVegetationMask(p);
            if (ctx.Rejected("vegetation", mask > veg.m_maxVegetation || mask < veg.m_minVegetation)) continue;
          }
          if (!veg.m_minOceanDepth.Equals(veg.m_maxOceanDepth))
          {
            var depth = hmap.GetOceanDepth(p);
            if (ctx.Rejected("ocean", depth < veg.m_minOceanDepth || depth > veg.m_maxOceanDepth)) continue;
          }
          if (ctx.Rejected("tilt", normal.y < maxCos || normal.y > minCos)) continue;
          if (veg.m_terrainDeltaRadius > 0f)
          {
            zs.GetTerrainDelta(p, veg.m_terrainDeltaRadius, out var delta, out _);
            if (ctx.Rejected("terrain", delta > veg.m_maxTerrainDelta || delta < veg.m_minTerrainDelta)) continue;
          }
          if (veg.m_minDistanceFromCenter > 0f || veg.m_maxDistanceFromCenter > 0f)
          {
            var distance = Utils.LengthXZ(p);
            if (ctx.Rejected("distance",
              (veg.m_minDistanceFromCenter > 0f && distance < veg.m_minDistanceFromCenter) ||
              (veg.m_maxDistanceFromCenter > 0f && distance > veg.m_maxDistanceFromCenter))) continue;
          }
          if (veg.m_inForest)
          {
            var forest = WorldGenerator.GetForestFactor(p);
            if (ctx.Rejected("forest", forest < veg.m_forestTresholdMin || forest > veg.m_forestTresholdMax)) continue;
          }
          if (veg.m_surroundCheckVegetation)
          {
            var sum = 0f;
            for (var layer = 0; layer < veg.m_surroundCheckLayers; layer++)
            {
              var layerDistance = (float)(layer + 1) / veg.m_surroundCheckLayers * veg.m_surroundCheckDistance;
              for (var i = 0; i < 6; i++)
              {
                var angle = (float)(i / 6.0 * Math.PI * 2.0);
                var mask = hmap.GetVegetationMask(p + new Vector3(Mathf.Sin(angle) * layerDistance, 0f, Mathf.Cos(angle) * layerDistance));
                sum += mask * (float)((1.0 - layerDistance) / (veg.m_surroundCheckDistance * 2.0));
              }
            }
            ctx.SurroundSamples.Add(sum);
            var surroundFails = true;
            if (ctx.SurroundSamples.Count >= 10)
            {
              var max = ctx.SurroundSamples.Max();
              var average = ctx.SurroundSamples.Average();
              surroundFails = sum < average + (max - average) * veg.m_surroundBetterThanAverage;
            }
            if (ctx.Rejected("surround", surroundFails)) continue;
          }
          if (ctx.Rejected("clear", clearAreas.Any(area =>
            p.x > area.Center.x - area.Radius && p.x < area.Center.x + area.Radius &&
            p.z > area.Center.z - area.Radius && p.z < area.Center.z + area.Radius))) continue;
          if (veg.m_snapToWater) p.y = 30f;
          p.y += veg.m_groundOffset;
          Quaternion rotation;
          if (veg.m_chanceToUseGroundTilt > 0f && UnityEngine.Random.value <= veg.m_chanceToUseGroundTilt)
          {
            var yawRotation = Quaternion.Euler(0f, yaw, 0f);
            rotation = Quaternion.LookRotation(Vector3.Cross(normal, yawRotation * Vector3.forward), normal);
          }
          else
            rotation = Quaternion.Euler(tiltX, yaw, tiltZ);
          Instantiate(ctx, veg, p, rotation, scale, wanted && hasView && pars.Contains(p) && ctx.Roll());
          placedAny = true;
        }
        if (placedAny) successes++;
        if (successes >= count) break;
      }
    }
  }

  // With a seed, objects that are not kept are still created so that they block later vegetation, like in the game.
  private static void Instantiate(Context ctx, ZoneSystem.ZoneVegetation veg, Vector3 p, Quaternion rotation, float scale, bool keep)
  {
    ctx.Placed++;
    if (!keep && !ctx.Pars.SeedGiven) return;
    var view = veg.m_prefab.GetComponent<ZNetView>();
    if (!view)
    {
      var plain = UnityEngine.Object.Instantiate(veg.m_prefab, p, rotation);
      plain.transform.localScale = new Vector3(scale, scale, scale);
      ctx.Temporary.Add((plain, null));
      return;
    }
    if (!keep) ZNetView.StartGhostInit();
    try
    {
      var obj = UnityEngine.Object.Instantiate(veg.m_prefab, p, rotation);
      var component = obj.GetComponent<ZNetView>();
      if (!scale.Equals(obj.transform.localScale.x))
      {
        component.SetLocalScale(new Vector3(scale, scale, scale));
        foreach (var collider in obj.GetComponentsInChildren<Collider>())
        {
          collider.enabled = false;
          collider.enabled = true;
        }
      }
      if (keep)
      {
        ctx.Spawned++;
        if (!ZNet.instance.IsServer())
          ZDOMan.instance.ClientChanged(component.GetZDO().m_uid);
      }
      else
        ctx.Temporary.Add((obj, component.GetZDO()));
    }
    finally
    {
      if (!keep) ZNetView.FinishGhostInit();
    }
  }

  private static Context Run(SpawnVegetationParameters pars)
  {
    var zs = ZoneSystem.instance;
    var ctx = new Context(pars);
    if (pars.SeedGiven)
      ctx.Existing = [.. ZNetScene.instance.m_instances.Values];
    var state = UnityEngine.Random.state;
    try
    {
      var min = ZoneSystem.GetZone(pars.From - new Vector3(pars.Reach, 0f, pars.Reach));
      var max = ZoneSystem.GetZone(pars.From + new Vector3(pars.Reach, 0f, pars.Reach));
      for (var x = min.x; x <= max.x; x++)
        for (var y = min.y; y <= max.y; y++)
        {
          Vector2s zone = new(x, y);
          if (!zs.IsZoneLoaded(zone) || !zs.m_zones.TryGetValue(zone, out var data))
          {
            ctx.SkippedZones++;
            continue;
          }
          var zoneMap = data.m_root.GetComponentInChildren<Heightmap>();
          if (!zoneMap)
          {
            ctx.SkippedZones++;
            continue;
          }
          List<(Vector3, float)> clearAreas = [];
          if (zs.m_locationInstances.TryGetValue(zone, out var location) && location.m_location.m_clearArea)
            clearAreas.Add((location.m_position, location.m_location.m_exteriorRadius));
          PlaceZone(ctx, zone, zoneMap, clearAreas);
        }
    }
    finally
    {
      UnityEngine.Random.state = state;
      foreach (var (obj, zdo) in ctx.Temporary)
      {
        if (zdo != null)
        {
          UndoHelper.RemoveSpawnAction(zdo);
          if (zdo.IsOwner()) ZDOMan.instance.DestroyZDO(zdo);
        }
        UnityEngine.Object.Destroy(obj);
      }
    }
    return ctx;
  }

  public SpawnVegetationCommand()
  {
    SpawnVegetationAutoComplete autoComplete = new();
    Helper.Command(Name, "Spawns vegetation using the world generation rules", (args) =>
    {
      SpawnVegetationParameters pars = new(args);
      Context ctx = null!;
      UndoHelper.Run(() => ctx = Run(pars));
      Player.m_localPlayer?.Message(MessageHud.MessageType.TopLeft, "Spawning vegetation", ctx.Spawned, null);
      args.Context.AddString($"Spawned: {ctx.Spawned} vegetation at {Helper.PrintVectorXZY(pars.From)} (seed {pars.Seed}).");
      if (ctx.SkippedZones > 0)
        args.Context.AddString($"Skipped {ctx.SkippedZones} zones that are not loaded.");
      if (ctx.Rejects.Count > 0)
        args.Context.AddString("Rejected by: " + string.Join(", ", ctx.Rejects.OrderByDescending(kvp => kvp.Value).Select(kvp => $"{kvp.Key} {kvp.Value}")));
    });
  }
}
