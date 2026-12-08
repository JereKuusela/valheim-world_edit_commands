using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace WorldEditCommands;

///<summary>Moves the terrain past the ±8 meter dig limit by leveling the base with terrain modifiers and fitting the rest with the terrain compiler.</summary>
public static class TerrainBase
{
  private const string PrefabName = "digg_v2";
  private static readonly int PrefabHash = PrefabName.GetStableHashCode();
  private const int MaxObjects = 2000;
  private const float DigLimit = 8f;

  public class Snapshot
  {
    public float[] Heights = [];
    public float[] Deltas = [];
  }

  private class Mod
  {
    public Vector3 Pos;
    public float VsRadius;
    public float LevelOffset;
    public bool Level;
    public float LevelRadius;
    public bool Square;
    public bool Smooth;
    public float SmoothRadius;
    public float SmoothPower;
    public bool Player;
    public int SortOrder;
  }

  private class Entry
  {
    public HeightNode Node = null!;
    public long Key;
    public float Target;
    public float Pre;
    public float Anchor;
  }

  private class Vertex : BasePoint
  {
    public float BaseY;
  }

  private static long ToKey(int x, int z) => BasePlanner.ToKey(x, z);

  public static Snapshot Capture(List<HeightNode> nodes)
  {
    Snapshot snapshot = new()
    {
      Heights = new float[nodes.Count],
      Deltas = new float[nodes.Count]
    };
    for (var i = 0; i < nodes.Count; i++)
    {
      var node = nodes[i];
      var compiler = node.Compiler;
      if (compiler == null) continue;
      snapshot.Heights[i] = compiler.m_hmap.m_heights[node.Index];
      snapshot.Deltas[i] = compiler.m_levelDelta[node.Index] + compiler.m_smoothDelta[node.Index];
    }
    return snapshot;
  }

  ///<summary>Fits the terrain to the heights produced by the previous operations. Must be called before saving. Without a tolerance, it is picked automatically.</summary>
  public static void Apply(List<HeightNode> nodes, Snapshot snapshot, float? tolerance)
  {
    var prefab = ZNetScene.instance.GetPrefab(PrefabHash);
    if (!prefab) throw new InvalidOperationException($"Unable to find the {PrefabName} prefab.");
    var entries = GetEntries(nodes, snapshot);
    if (entries.Count == 0) return;
    var scale = entries[0].Node.Compiler!.m_hmap.m_scale;
    var heightmaps = entries.Select(e => e.Node.Compiler!.m_hmap).Distinct().ToList();

    Dictionary<long, Vertex> vertices = [];
    foreach (var entry in entries)
    {
      if (vertices.ContainsKey(entry.Key)) continue;
      vertices[entry.Key] = new() { Target = entry.Target, BaseY = entry.Node.Compiler!.m_hmap.transform.position.y };
    }

    var removed = FindOld(vertices, scale);
    Simulate(entries, heightmaps, removed, []);
    foreach (var entry in entries)
      vertices[entry.Key].Current = entry.Pre;

    List<BaseDigg> plan;
    float used;
    var detail = 0f;
    if (tolerance.HasValue)
    {
      used = tolerance.Value;
      plan = BasePlanner.Plan(vertices, used, MaxObjects);
    }
    else
    {
      var auto = BasePlanner.PlanAuto(vertices, MaxObjects);
      plan = auto.Plan;
      used = auto.Tolerance;
      detail = auto.Detail;
    }
    if (plan.Count > MaxObjects)
      throw new InvalidOperationException($"<color=yellow>base</color> would need {plan.Count} objects. Use a smaller area, a higher tolerance or less random filtering.");

    var virtuals = plan.Select(d => CreateMod(d, scale, vertices)).ToList();
    Simulate(entries, heightmaps, removed, virtuals);

    var unreachable = 0;
    foreach (var entry in entries)
    {
      var compiler = entry.Node.Compiler!;
      var index = entry.Node.Index;
      var wanted = Mathf.Clamp(entry.Target, entry.Anchor - DigLimit, entry.Anchor + DigLimit);
      if (Mathf.Abs(wanted - entry.Target) > 0.001f) unreachable++;
      var delta = wanted - entry.Pre;
      compiler.m_levelDelta[index] = delta;
      compiler.m_smoothDelta[index] = 0f;
      compiler.m_modifiedHeight[index] = delta != 0f;
    }

    foreach (var modifier in removed)
    {
      var zdo = modifier.m_nview.GetZDO();
      UndoHelper.AddRemoveAction(zdo);
      modifier.m_nview.ClaimOwnership();
      ZNetScene.instance.Destroy(modifier.gameObject);
    }
    var time = ZNet.instance.GetTime().Ticks;
    for (var i = 0; i < plan.Count; i++)
      Spawn(prefab, plan[i], scale, time + i, vertices);

    var message = $"Base: {plan.Count} object(s) created, {removed.Count} removed (tolerance {used:0.#} m{(detail > 0f ? $", detail {detail:0.#} m ignored" : "")}).";
    if (unreachable > 0) message += $" {unreachable} point(s) are still beyond the dig limit.";
    Console.instance.AddString(message);
  }

  private static List<Entry> GetEntries(List<HeightNode> nodes, Snapshot snapshot)
  {
    List<Entry> entries = [];
    for (var i = 0; i < nodes.Count; i++)
    {
      var node = nodes[i];
      var compiler = node.Compiler;
      if (compiler == null) continue;
      var after = compiler.m_levelDelta[node.Index] + compiler.m_smoothDelta[node.Index];
      var target = snapshot.Heights[i] + after - snapshot.Deltas[i];
      // Voided terrain has no height.
      if (float.IsNaN(target) || float.IsInfinity(target)) continue;
      var scale = compiler.m_hmap.m_scale;
      entries.Add(new()
      {
        Node = node,
        Target = target,
        Key = ToKey(Mathf.RoundToInt(node.Position.x / scale), Mathf.RoundToInt(node.Position.z / scale))
      });
    }
    return entries;
  }

  private static IEnumerable<long> Footprint(Vector3 pos, float radius, bool square, float scale)
  {
    var cx = Mathf.FloorToInt(pos.x / scale + 0.5f);
    var cz = Mathf.FloorToInt(pos.z / scale + 0.5f);
    var num = radius / scale;
    var k = Mathf.CeilToInt(num);
    for (var z = -k; z <= k; z++)
    {
      for (var x = -k; x <= k; x++)
      {
        if (square || !(Vector2.Distance(Vector2.zero, new Vector2(x, z)) > num))
          yield return ToKey(cx + x, cz + z);
      }
    }
  }

  // Only objects fully inside the selection are replaced, others would leave their surroundings without a fix.
  private static HashSet<TerrainModifier> FindOld(Dictionary<long, Vertex> vertices, float scale)
  {
    HashSet<TerrainModifier> removed = [];
    foreach (var modifier in TerrainModifier.GetAllInstances())
    {
      if (!modifier || !modifier.m_nview || !modifier.m_nview.IsValid()) continue;
      var zdo = modifier.m_nview.GetZDO();
      if (zdo.GetPrefab() != PrefabHash) continue;
      if (!zdo.GetBool("HasFieldsTerrainModifier") || zdo.GetInt("TerrainModifier.m_playerModifiction", 1) != 0) continue;
      if (Footprint(modifier.transform.position, modifier.m_levelRadius, modifier.m_square, scale).All(vertices.ContainsKey))
        removed.Add(modifier);
    }
    return removed;
  }

  private static Mod CreateMod(BaseDigg digg, float scale, Dictionary<long, Vertex> vertices)
  {
    var radius = BasePlanner.GetRadius(digg.Circle, digg.Size, scale);
    return new()
    {
      Pos = new(digg.X * scale, digg.Height + vertices[ToKey(digg.X, digg.Z)].BaseY, digg.Z * scale),
      Level = true,
      LevelRadius = radius,
      VsRadius = radius,
      Square = !digg.Circle
    };
  }

  private static void Spawn(GameObject prefab, BaseDigg digg, float scale, long time, Dictionary<long, Vertex> vertices)
  {
    var mod = CreateMod(digg, scale, vertices);
    var view = prefab.GetComponent<ZNetView>();
    var hash = PrefabHash;
    try
    {
      var zdo = ZDOMan.instance.CreateNewZDO(mod.Pos, hash);
      ZNetView.m_initZDO = zdo;
      zdo.Type = view.m_type;
      // Distant terrain applies modifiers so the base is visible from far away.
      zdo.Distant = true;
      zdo.Persistent = true;
      zdo.m_prefab = hash;
      zdo.m_rotation = Vector3.zero;
      zdo.Set(ZDOVars.s_terrainModifierTimeCreated, time);
      zdo.Set(Hash.HasFields, true);
      zdo.Set("HasFieldsTerrainModifier", true);
      zdo.Set("TerrainModifier.m_level", true);
      zdo.Set("TerrainModifier.m_smooth", false);
      zdo.Set("TerrainModifier.m_paintCleared", false);
      zdo.Set("TerrainModifier.m_playerModifiction", false);
      zdo.Set("TerrainModifier.m_sortOrder", 0);
      zdo.Set("TerrainModifier.m_square", mod.Square);
      zdo.Set("TerrainModifier.m_levelOffset", 0f);
      zdo.Set("TerrainModifier.m_levelRadius", mod.LevelRadius);
      zdo.DataRevision = 0;
      zdo.IncreaseDataRevision();
      var obj = UnityEngine.Object.Instantiate(prefab, mod.Pos, Quaternion.identity);
      if (!ZNet.instance.IsServer())
        ZDOMan.instance.ClientChanged(obj.GetComponent<ZNetView>().GetZDO().m_uid);
    }
    finally
    {
      ZNetView.m_initZDO = null;
    }
  }

  private static List<Mod> BuildOrder(HashSet<TerrainModifier> removed, List<Mod> virtuals)
  {
    List<Mod> mods = [];
    var inserted = false;
    foreach (var item in TerrainModifier.GetAllInstances())
    {
      if (!item || !item.enabled || removed.Contains(item)) continue;
      // New objects are the newest so they come after the others with the same sort order.
      if (!inserted && (item.m_playerModifiction || item.m_sortOrder > 0))
      {
        mods.AddRange(virtuals);
        inserted = true;
      }
      mods.Add(new()
      {
        Pos = item.transform.position,
        VsRadius = item.GetRadius(),
        LevelOffset = item.m_levelOffset,
        Level = item.m_level,
        LevelRadius = item.m_levelRadius,
        Square = item.m_square,
        Smooth = item.m_smooth,
        SmoothRadius = item.m_smoothRadius,
        SmoothPower = item.m_smoothPower,
        Player = item.m_playerModifiction,
        SortOrder = item.m_sortOrder
      });
    }
    if (!inserted) mods.AddRange(virtuals);
    return mods;
  }

  ///<summary>Replays the terrain modifiers like the game does to get the heights before the terrain compiler.</summary>
  private static void Simulate(List<Entry> entries, List<Heightmap> heightmaps, HashSet<TerrainModifier> removed, List<Mod> virtuals)
  {
    var mods = BuildOrder(removed, virtuals);
    Dictionary<Heightmap, (float[] Pre, float[] Anchor)> results = [];
    foreach (var hmap in heightmaps)
      results[hmap] = Simulate(hmap, mods);
    foreach (var entry in entries)
    {
      var result = results[entry.Node.Compiler!.m_hmap];
      entry.Pre = result.Pre[entry.Node.Index];
      entry.Anchor = result.Anchor[entry.Node.Index];
    }
  }

  private static bool IsInRange(Heightmap hmap, Mod mod)
  {
    var num = mod.VsRadius + 4f;
    var pos = hmap.transform.position;
    var half = hmap.m_width * hmap.m_scale * 0.5f;
    if (mod.Pos.x + num < pos.x - half) return false;
    if (mod.Pos.x - num > pos.x + half) return false;
    if (mod.Pos.z + num < pos.z - half) return false;
    if (mod.Pos.z - num > pos.z + half) return false;
    return true;
  }

  private static (float[] Pre, float[] Anchor) Simulate(Heightmap hmap, List<Mod> mods)
  {
    var heights = hmap.m_buildData.m_baseHeights.ToArray();
    float[]? snapshot = null;
    float[]? levelOnly = null;
    foreach (var mod in mods)
    {
      if (!IsInRange(hmap, mod)) continue;
      if (mod.Player && snapshot == null)
      {
        snapshot = (float[])heights.Clone();
        levelOnly = (float[])heights.Clone();
      }
      var pos = mod.Pos + Vector3.up * mod.LevelOffset;
      if (mod.Level)
        Level(hmap, heights, snapshot, levelOnly, pos, mod.LevelRadius, mod.Square, mod.Player);
      if (mod.Smooth)
        Smooth(hmap, heights, levelOnly, pos, mod.SmoothRadius, mod.SmoothPower, mod.Player);
    }
    return (heights, snapshot ?? heights);
  }

  private static void Level(Heightmap hmap, float[] heights, float[]? snapshot, float[]? levelOnly, Vector3 worldPos, float radius, bool square, bool player)
  {
    hmap.WorldToVertexMask(worldPos, out var x, out var y);
    var local = worldPos - hmap.transform.position;
    var num = radius / hmap.m_scale;
    var k = Mathf.CeilToInt(num);
    var width = hmap.m_width + 1;
    var center = new Vector2(x, y);
    for (var i = y - k; i <= y + k; i++)
    {
      for (var j = x - k; j <= x + k; j++)
      {
        if (!square && Vector2.Distance(center, new Vector2(j, i)) > num) continue;
        if (j < 0 || i < 0 || j >= width || i >= width) continue;
        var height = local.y;
        if (player)
        {
          var anchor = snapshot![i * width + j];
          height = levelOnly![i * width + j] = Mathf.Clamp(height, anchor - DigLimit, anchor + DigLimit);
        }
        heights[i * width + j] = height;
      }
    }
  }

  private static void Smooth(Heightmap hmap, float[] heights, float[]? levelOnly, Vector3 worldPos, float radius, float power, bool player)
  {
    hmap.WorldToVertex(worldPos, out var x, out var y);
    var target = worldPos.y - hmap.transform.position.y;
    var num = radius / hmap.m_scale;
    var k = Mathf.CeilToInt(num);
    var width = hmap.m_width + 1;
    var center = new Vector2(x, y);
    for (var i = y - k; i <= y + k; i++)
    {
      for (var j = x - k; j <= x + k; j++)
      {
        var distance = Vector2.Distance(center, new Vector2(j, i));
        if (distance > num) continue;
        if (j < 0 || i < 0 || j >= width || i >= width) continue;
        var ratio = distance / num;
        ratio = power != 3f ? Mathf.Pow(ratio, power) : ratio * ratio * ratio;
        var height = heights[i * width + j];
        var value = Mathf.LerpUnclamped(height, target, 1f - ratio);
        if (player)
        {
          var anchor = levelOnly![i * width + j];
          value = Mathf.Clamp(value, anchor - 1f, anchor + 1f);
        }
        heights[i * width + j] = value;
      }
    }
  }
}
