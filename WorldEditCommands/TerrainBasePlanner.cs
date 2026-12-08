using System;
using System.Collections.Generic;
using System.Linq;
namespace WorldEditCommands;

// No game dependencies so that the planning can be unit tested.
public class BasePoint
{
  public float Target;
  public float Current;
}

public class BaseDigg
{
  public int X;
  public int Z;
  public int Size;
  public bool Circle;
  public float Height;
}

public static class BasePlanner
{
  public class Shape
  {
    public int Size;
    public bool Circle;
    public int Area;
    // Distance of the shape edge from the center on each row (index is the row offset).
    public int[] HalfWidths = [];
  }

  private static int HalfWidth(int size, int row)
  {
    var rest = size * size - row * row;
    var width = (int)Math.Sqrt(rest);
    while (width * width > rest) width--;
    while ((width + 1) * (width + 1) <= rest) width++;
    return width;
  }

  public static (int X, int Z)[] Offsets(int size, bool circle)
  {
    List<(int, int)> offsets = [];
    for (var z = -size; z <= size; z++)
    {
      for (var x = -size; x <= size; x++)
      {
        if (!circle || x * x + z * z <= size * size) offsets.Add((x, z));
      }
    }
    return [.. offsets];
  }

  // Largest first, squares before circles of the same area.
  public static List<Shape> CreateShapes(int maxSize)
  {
    List<Shape> shapes = [];
    for (var k = 0; k <= maxSize; k++)
    {
      shapes.Add(new() { Size = k, Circle = false, Area = (2 * k + 1) * (2 * k + 1), HalfWidths = Enumerable.Repeat(k, k + 1).ToArray() });
      if (k == 0) continue;
      var widths = Enumerable.Range(0, k + 1).Select(row => HalfWidth(k, row)).ToArray();
      var area = widths[0] * 2 + 1 + 2 * widths.Skip(1).Sum(w => 2 * w + 1);
      shapes.Add(new() { Size = k, Circle = true, Area = area, HalfWidths = widths });
    }
    return [.. shapes.OrderByDescending(s => s.Area).ThenBy(s => s.Circle)];
  }

  public static long ToKey(int x, int z) => ((long)x << 32) ^ (uint)z;
  public static int KeyX(long key) => (int)(key >> 32);
  public static int KeyZ(long key) => (int)(key & 0xFFFFFFFF);

  // Footprints include a little extra so that the vertices at the exact distance are always included.
  public static float GetRadius(bool circle, int size, float scale)
  {
    if (size == 0) return 0f;
    return circle ? (size + 0.001f) * scale : (size - 0.01f) * scale;
  }

  // Returned in creation order. Both directions are tried because the better one depends on if the result is a hill or a pit.
  // Planning stops early when the object count exceeds maxObjects (the result is then only usable for the count).
  public static List<BaseDigg> Plan<T>(IReadOnlyDictionary<long, T> points, float tolerance, int maxObjects = int.MaxValue) where T : BasePoint
  {
    var high = Plan(points, tolerance, true, maxObjects);
    var low = Plan(points, tolerance, false, maxObjects);
    return low.Count < high.Count ? low : high;
  }

  public const float AutoMinTolerance = 3f;
  // Matches the world editor, which leaves the regular terrain at most 5 meters of work.
  public const float AutoMaxTolerance = 5f;
  // A higher tolerance leaves less dig room so it is only used when it saves many objects.
  public const float AutoHardTolerance = 7f;
  public const int AutoManyObjects = 100;
  private const int AutoBlur = 2;

  public class AutoResult
  {
    public List<BaseDigg> Plan = [];
    public float Tolerance;
    // Height detail that the objects don't follow (the terrain edits make it up). Zero when the objects follow the targets.
    public float Detail;
  }

  ///<summary>Picks the tolerance by raising it while that saves a fifth of the objects, and tries following the smoothed targets (prescan).</summary>
  public static AutoResult PlanAuto<T>(IReadOnlyDictionary<long, T> points, int maxObjects = int.MaxValue) where T : BasePoint
  {
    // Noise needs at least that much tolerance when followed so lower ones aren't worth planning.
    var smooth = Smooth(points, out var detail);
    var start = Math.Min(AutoMaxTolerance, Math.Max(AutoMinTolerance, (float)Math.Ceiling(detail)));
    var best = Search(points, 0f, start, maxObjects)!;
    // Detail carried over from the original ground (not leveled) is cheaper to leave to the terrain edits.
    if (best.Plan.Count > 3 && detail > 0.01f)
    {
      var other = Search(smooth, detail, AutoMinTolerance, maxObjects);
      if (other != null && (other.Plan.Count <= best.Plan.Count * 0.8f || (best.Plan.Count > maxObjects && other.Plan.Count <= best.Plan.Count)))
        best = other;
    }
    return best;
  }

  // Tries the tolerances and picks the smallest one that is within a fourth of the fewest objects.
  private static AutoResult? Search<T>(IReadOnlyDictionary<long, T> points, float detail, float start, int maxObjects) where T : BasePoint
  {
    List<AutoResult> results = [];
    for (var tolerance = start; tolerance <= AutoHardTolerance; tolerance += 1f)
    {
      if (results.Count > 0 && results[results.Count - 1].Plan.Count <= 3) break;
      if (tolerance > AutoMaxTolerance && (results.Count == 0 || results.Min(r => r.Plan.Count) < AutoManyObjects)) break;
      // The detail uses part of the tolerance.
      var planTolerance = tolerance - detail;
      if (planTolerance < 1f) continue;
      results.Add(new() { Plan = Plan(points, planTolerance, maxObjects), Tolerance = tolerance, Detail = detail });
    }
    if (results.Count == 0) return null;
    var fewest = results.Min(r => r.Plan.Count);
    return results.First(r => r.Plan.Count <= fewest * 1.25f);
  }

  // Averages the targets so that detail (like noise of the original ground) is left out.
  // Rare spikes are ignored in the detail amount, the terrain edits make them up (they only lose some dig room).
  private static Dictionary<long, BasePoint> Smooth<T>(IReadOnlyDictionary<long, T> points, out float detail) where T : BasePoint
  {
    Dictionary<long, BasePoint> result = new(points.Count);
    var deviations = new float[points.Count];
    var index = 0;
    foreach (var kvp in points)
    {
      var x = KeyX(kvp.Key);
      var z = KeyZ(kvp.Key);
      var sum = 0f;
      var count = 0;
      for (var dz = -AutoBlur; dz <= AutoBlur; dz++)
      {
        for (var dx = -AutoBlur; dx <= AutoBlur; dx++)
        {
          if (!points.TryGetValue(ToKey(x + dx, z + dz), out var point)) continue;
          sum += point.Target;
          count++;
        }
      }
      var mean = sum / count;
      deviations[index++] = Math.Abs(kvp.Value.Target - mean);
      result[kvp.Key] = new() { Target = mean, Current = kvp.Value.Current };
    }
    Array.Sort(deviations);
    detail = deviations.Length == 0 ? 0f : deviations[(int)((deviations.Length - 1) * 0.95f)];
    return result;
  }

  // Plans from the last created object to the first. Later objects override earlier ones so
  // an object only has to fit the points that are not already covered by a later object.
  // The tolerance is vertical: an object's height is within the tolerance of every point it is responsible for.
  public static List<BaseDigg> Plan<T>(IReadOnlyDictionary<long, T> points, float tolerance, bool topFirst, int maxObjects = int.MaxValue) where T : BasePoint
  {
    List<BaseDigg> plan = [];
    if (points.Count == 0) return plan;
    var minX = int.MaxValue;
    var maxX = int.MinValue;
    var minZ = int.MaxValue;
    var maxZ = int.MinValue;
    foreach (var key in points.Keys)
    {
      minX = Math.Min(minX, KeyX(key));
      maxX = Math.Max(maxX, KeyX(key));
      minZ = Math.Min(minZ, KeyZ(key));
      maxZ = Math.Max(maxZ, KeyZ(key));
    }
    var w = maxX - minX + 1;
    var h = maxZ - minZ + 1;
    var exists = new bool[w * h];
    var target = new float[w * h];
    var need = new bool[w * h];
    var covered = new bool[w * h];
    List<int> seeds = [];
    foreach (var kvp in points)
    {
      var index = (KeyZ(kvp.Key) - minZ) * w + KeyX(kvp.Key) - minX;
      exists[index] = true;
      target[index] = kvp.Value.Target;
      if (Math.Abs(kvp.Value.Target - kvp.Value.Current) > tolerance)
      {
        need[index] = true;
        seeds.Add(index);
      }
    }
    var ordered = (topFirst ? seeds.OrderByDescending(i => target[i]) : seeds.OrderBy(i => target[i])).ThenBy(i => i / w).ThenBy(i => i % w).ToList();
    var range = tolerance * 2f;
    var stride = w + 1;
    var badSum = new int[stride * (h + 1)];
    var hitSum = new int[stride * (h + 1)];
    var shapes = CreateShapes((Math.Min(w, h) - 1) / 2);

    int Sum(int[] sums, int x0, int z0, int x1, int z1) =>
      sums[(z1 + 1) * stride + x1 + 1] - sums[z0 * stride + x1 + 1] - sums[(z1 + 1) * stride + x0] + sums[z0 * stride + x0];

    foreach (var seed in ordered)
    {
      if (!need[seed]) continue;
      if (plan.Count > maxObjects) break;
      var sx = seed % w;
      var sz = seed / w;
      var low = topFirst ? target[seed] - range : target[seed];
      var high = topFirst ? target[seed] : target[seed] + range;
      bool Valid(int i) => exists[i] && (covered[i] || (target[i] >= low && target[i] <= high));
      var rowRun = 1;
      for (var x = sx - 1; x >= 0 && Valid(sz * w + x); x--) rowRun++;
      for (var x = sx + 1; x < w && Valid(sz * w + x); x++) rowRun++;
      var colRun = 1;
      for (var z = sz - 1; z >= 0 && Valid(z * w + sx); z--) colRun++;
      for (var z = sz + 1; z < h && Valid(z * w + sx); z++) colRun++;
      // Shapes must fit the valid runs through the seed. A circle has a run of at least sqrt(2) * size - 1 through any of its points.
      var maxSquare = (Math.Min(rowRun, colRun) - 1) / 2;
      var maxCircle = (int)((Math.Max(rowRun, colRun) + 1) / 1.414) + 1;
      // Points outside the band (or missing) can't be part of the object. Covered points are free.
      for (var z = 0; z < h; z++)
      {
        var rowBad = 0;
        var rowHit = 0;
        for (var x = 0; x < w; x++)
        {
          var i = z * w + x;
          if (!exists[i] || (!covered[i] && (target[i] < low || target[i] > high))) rowBad++;
          if (need[i]) rowHit++;
          badSum[(z + 1) * stride + x + 1] = badSum[z * stride + x + 1] + rowBad;
          hitSum[(z + 1) * stride + x + 1] = hitSum[z * stride + x + 1] + rowHit;
        }
      }

      Shape? bestShape = null;
      var bestX = 0;
      var bestZ = 0;
      var bestHits = 0;
      foreach (var shape in shapes)
      {
        var k = shape.Size;
        if (k > (shape.Circle ? maxCircle : maxSquare)) continue;
        for (var cz = Math.Max(k, sz - k); cz <= Math.Min(h - 1 - k, sz + k); cz++)
        {
          for (var cx = Math.Max(k, sx - k); cx <= Math.Min(w - 1 - k, sx + k); cx++)
          {
            var hits = 0;
            if (!shape.Circle)
            {
              if (cx - k < 0 || cz - k < 0 || cx + k >= w || cz + k >= h) continue;
              if (Sum(badSum, cx - k, cz - k, cx + k, cz + k) > 0) continue;
              hits = Sum(hitSum, cx - k, cz - k, cx + k, cz + k);
            }
            else
            {
              var dx = cx - sx;
              var dz = cz - sz;
              if (dx * dx + dz * dz > k * k) continue;
              var valid = true;
              for (var row = -k; row <= k; row++)
              {
                var z = cz + row;
                var half = shape.HalfWidths[Math.Abs(row)];
                if (z < 0 || z >= h || cx - half < 0 || cx + half >= w) { valid = false; break; }
                if (Sum(badSum, cx - half, z, cx + half, z) > 0) { valid = false; break; }
                hits += Sum(hitSum, cx - half, z, cx + half, z);
              }
              if (!valid) continue;
            }
            if (hits <= bestHits) continue;
            bestHits = hits;
            bestX = cx;
            bestZ = cz;
            bestShape = shape;
          }
        }
        if (bestShape != null) break;
      }
      // The single point shape always fits so this is only for safety.
      if (bestShape == null) continue;

      var min = float.MaxValue;
      var max = float.MinValue;
      for (var row = -bestShape.Size; row <= bestShape.Size; row++)
      {
        var half = bestShape.HalfWidths[Math.Abs(row)];
        for (var x = bestX - half; x <= bestX + half; x++)
        {
          var i = (bestZ + row) * w + x;
          if (!covered[i])
          {
            min = Math.Min(min, target[i]);
            max = Math.Max(max, target[i]);
          }
          covered[i] = true;
          need[i] = false;
        }
      }
      plan.Add(new() { X = minX + bestX, Z = minZ + bestZ, Size = bestShape.Size, Circle = bestShape.Circle, Height = (min + max) / 2f });
    }
    plan.Reverse();
    return plan;
  }
}
