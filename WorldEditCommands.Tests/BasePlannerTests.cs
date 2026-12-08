using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
namespace WorldEditCommands.Tests;

public class BasePlannerTests
{
  private const float Tolerance = 3f;

  private static Dictionary<long, BasePoint> Grid(int minX, int maxX, int minZ, int maxZ, Func<int, int, float> target, Func<int, int, float>? current = null)
  {
    Dictionary<long, BasePoint> points = [];
    for (var z = minZ; z <= maxZ; z++)
    {
      for (var x = minX; x <= maxX; x++)
        points[BasePlanner.ToKey(x, z)] = new() { Target = target(x, z), Current = current?.Invoke(x, z) ?? 0f };
    }
    return points;
  }

  private static IEnumerable<long> Footprint(BaseDigg digg) =>
    BasePlanner.Offsets(digg.Size, digg.Circle).Select(o => BasePlanner.ToKey(digg.X + o.X, digg.Z + o.Z));

  private static Dictionary<long, BasePoint> CircleGrid(int radius, Func<int, int, float> target, Func<int, int, float>? current = null)
  {
    var points = Grid(-radius, radius, -radius, radius, target, current);
    foreach (var key in points.Keys.ToList())
    {
      var x = BasePlanner.KeyX(key);
      var z = BasePlanner.KeyZ(key);
      if (x * x + z * z > radius * radius) points.Remove(key);
    }
    return points;
  }

  // Same as the terrain command smooth multiplier.
  private static float Smooth(float smooth, float distance) => (1f - distance) >= smooth ? 1f : (1f - distance) / smooth;
  private static float Distance(int x, int z) => (float)Math.Sqrt(x * x + z * z);

  // Replays the objects in creation order like the game does (later ones override earlier ones).
  private static Dictionary<long, float> Replay(Dictionary<long, BasePoint> points, List<BaseDigg> plan)
  {
    var heights = points.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Current);
    foreach (var digg in plan)
    {
      foreach (var key in Footprint(digg))
      {
        // Objects can't affect points outside the selection.
        Assert.True(heights.ContainsKey(key), $"Object at {digg.X},{digg.Z} size {digg.Size} reaches outside the points.");
        heights[key] = digg.Height;
      }
    }
    return heights;
  }

  private static void AssertFits(Dictionary<long, BasePoint> points, List<BaseDigg> plan, float tolerance = Tolerance)
  {
    var heights = Replay(points, plan);
    foreach (var kvp in points)
      Assert.InRange(Math.Abs(kvp.Value.Target - heights[kvp.Key]), 0f, tolerance + 0.001f);
  }

  [Fact]
  public void ToKey_RoundTripsNegativeValues()
  {
    foreach (var (x, z) in new[] { (0, 0), (-1, 5), (7, -9), (-4000, -4000), (4000, 4000) })
    {
      var key = BasePlanner.ToKey(x, z);
      Assert.Equal(x, BasePlanner.KeyX(key));
      Assert.Equal(z, BasePlanner.KeyZ(key));
    }
  }

  [Fact]
  public void Shapes_AreOrderedLargestFirst_AndIncludeSinglePoint()
  {
    var shapes = BasePlanner.CreateShapes(10);
    var sizes = shapes.Select(s => BasePlanner.Offsets(s.Size, s.Circle).Length).ToList();
    Assert.Equal(sizes.OrderByDescending(s => s), sizes);
    Assert.Equal(sizes, shapes.Select(s => s.Area));
    Assert.Contains(shapes, s => s.Size == 0 && !s.Circle && s.Area == 1);
    Assert.Equal(9, BasePlanner.Offsets(1, false).Length);
    Assert.Equal(5, BasePlanner.Offsets(1, true).Length);
  }

  [Theory]
  [InlineData(1, 1f)]
  [InlineData(4, 1f)]
  [InlineData(8, 1f)]
  [InlineData(3, 0.5f)]
  public void GetRadius_MatchesGameFootprint(int size, float scale)
  {
    // The game covers ceil(radius / scale) vertices in each direction.
    var square = BasePlanner.GetRadius(false, size, scale);
    Assert.Equal(size, (int)Math.Ceiling(square / scale));
    var circle = BasePlanner.GetRadius(true, size, scale);
    var reach = circle / scale;
    var included = BasePlanner.Offsets(size, true)
      .Select(o => (X: o.X, Z: o.Z)).ToHashSet();
    for (var z = -size; z <= size; z++)
    {
      for (var x = -size; x <= size; x++)
        Assert.Equal(included.Contains((x, z)), Math.Sqrt(x * x + z * z) <= reach);
    }
  }

  [Fact]
  public void GetRadius_SinglePointIsZero()
  {
    Assert.Equal(0f, BasePlanner.GetRadius(false, 0, 1f));
  }

  [Fact]
  public void Plan_NothingToDoWithinTolerance()
  {
    var points = Grid(0, 20, 0, 20, (x, z) => 2.9f);
    Assert.Empty(BasePlanner.Plan(points, Tolerance));
  }

  [Fact]
  public void Plan_SinglePoint_UsesSinglePointObject()
  {
    var points = Grid(0, 0, 0, 0, (x, z) => 20f);
    var plan = BasePlanner.Plan(points, Tolerance);
    var digg = Assert.Single(plan);
    Assert.Equal(0, digg.Size);
    Assert.Equal(20f, digg.Height);
  }

  [Fact]
  public void Plan_FlatSquare_UsesFewLargeObjects()
  {
    // 25 x 25 flat area exactly fits one 12 half-size square.
    var points = Grid(0, 24, 0, 24, (x, z) => 30f);
    var plan = BasePlanner.Plan(points, Tolerance);
    var digg = Assert.Single(plan);
    Assert.False(digg.Circle);
    Assert.Equal(12, digg.Size);
    Assert.Equal(30f, digg.Height);
    AssertFits(points, plan);
  }

  [Fact]
  public void Plan_LargeFlatArea_UsesSingleObject()
  {
    // 61 x 61 (rect=30) fits one square.
    var points = Grid(-30, 30, -30, 30, (x, z) => 40f);
    var plan = BasePlanner.Plan(points, Tolerance);
    var digg = Assert.Single(plan);
    Assert.Equal(30, digg.Size);
    AssertFits(points, plan);
  }

  [Fact]
  public void Plan_SteppedPyramid_UsesOneObjectPerLayer()
  {
    // 10 layers 3 meters apart (30 meter pyramid) with square outlines.
    var points = Grid(-30, 30, -30, 30, (x, z) => 3f * (10 - Math.Min(10, Math.Max(Math.Abs(x), Math.Abs(z)) / 3)));
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    Assert.InRange(plan.Count, 1, 3);
  }

  [Fact]
  public void Plan_Circle_UsesSingleCircle()
  {
    var points = CircleGrid(20, (x, z) => 40f);
    var plan = BasePlanner.Plan(points, Tolerance);
    var digg = Assert.Single(plan);
    Assert.True(digg.Circle);
    Assert.Equal(20, digg.Size);
    AssertFits(points, plan);
  }

  [Fact]
  public void Plan_LargeCircle_UsesSingleCircle()
  {
    var points = CircleGrid(100, (x, z) => 40f);
    var plan = BasePlanner.Plan(points, Tolerance);
    var digg = Assert.Single(plan);
    Assert.True(digg.Circle);
    Assert.Equal(100, digg.Size);
    AssertFits(points, plan);
  }

  [Fact]
  public void Plan_LargeSquare_UsesSingleSquare()
  {
    var points = Grid(-100, 100, -100, 100, (x, z) => 40f);
    var plan = BasePlanner.Plan(points, Tolerance);
    var digg = Assert.Single(plan);
    Assert.False(digg.Circle);
    Assert.Equal(100, digg.Size);
  }

  [Fact]
  public void Plan_LevelOverUnevenTerrain_UsesSingleCircle()
  {
    // Like: terrain level circle=30 on natural hills.
    var points = CircleGrid(30, (x, z) => 40f, (x, z) => 30f + 5f * (float)Math.Sin(x / 7f) * (float)Math.Cos(z / 9f));
    var plan = BasePlanner.Plan(points, Tolerance);
    Assert.Single(plan);
    AssertFits(points, plan);
  }

  [Fact]
  public void Plan_RaisedCone_UsesOneObjectPerLayer()
  {
    // Like: terrain raise circle=30 raise=30 smooth=0.5
    var points = CircleGrid(30, (x, z) => 30f * Smooth(0.5f, Distance(x, z) / 30f));
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    Assert.InRange(plan.Count, 1, 5);
  }

  [Fact]
  public void Plan_DugCone_UsesOneObjectPerLayer()
  {
    // Like: terrain raise circle=30 raise=-30 smooth=0.5
    var points = CircleGrid(30, (x, z) => -30f * Smooth(0.5f, Distance(x, z) / 30f));
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    Assert.InRange(plan.Count, 1, 5);
  }

  [Fact]
  public void Plan_RotatedRect_Fits()
  {
    // Like: terrain level rect=40,20 angle=30
    var angle = Math.PI / 6;
    var points = Grid(-30, 30, -30, 30, (x, z) => 40f);
    foreach (var key in points.Keys.ToList())
    {
      var x = BasePlanner.KeyX(key);
      var z = BasePlanner.KeyZ(key);
      var u = x * Math.Cos(angle) + z * Math.Sin(angle);
      var v = -x * Math.Sin(angle) + z * Math.Cos(angle);
      if (Math.Abs(u) > 20 || Math.Abs(v) > 10) points.Remove(key);
    }
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    // The stair stepped edges need small objects.
    Assert.InRange(plan.Count, 1, 37);
  }

  [Fact]
  public void Plan_DiagonalSlope_Fits()
  {
    // Like: terrain slope rect=30 angle=45
    var points = Grid(-30, 30, -30, 30, (x, z) => (x + z) * 0.7f);
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    // The height band is a diagonal strip so the objects are small.
    Assert.InRange(plan.Count, 1, 260);
  }

  [Fact]
  public void Plan_StopsAfterMaxObjects()
  {
    var points = CircleGrid(20, (x, z) => 40f);
    foreach (var key in points.Keys.ToList())
    {
      if (BasePlanner.KeyX(key) % 2 != 0) points.Remove(key);
    }
    Assert.Equal(11, BasePlanner.Plan(points, Tolerance, 10).Count);
    Assert.Equal(points.Count, BasePlanner.Plan(points, Tolerance).Count);
  }

  [Fact]
  public void Plan_PlateauWithHole_StacksObjects()
  {
    // A large plateau with a lower hole in the middle needs only two objects when one covers the other.
    var points = Grid(0, 8, 0, 8, (x, z) => x is >= 3 and <= 5 && z is >= 3 and <= 5 ? 20f : 40f);
    var plan = BasePlanner.Plan(points, Tolerance);
    Assert.Equal(2, plan.Count);
    AssertFits(points, plan);
    // The object that is created later is the smaller one.
    Assert.True(plan[1].Size < plan[0].Size);
  }

  [Fact]
  public void Plan_PlateauWithPeak_StacksObjects()
  {
    var points = Grid(0, 8, 0, 8, (x, z) => x is >= 3 and <= 5 && z is >= 3 and <= 5 ? 60f : 40f);
    var plan = BasePlanner.Plan(points, Tolerance);
    Assert.Equal(2, plan.Count);
    AssertFits(points, plan);
  }

  [Fact]
  public void Plan_Slope_FitsWithinTolerance()
  {
    // 45 degree slope.
    var points = Grid(0, 30, 0, 30, (x, z) => 20f + x);
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    // Slope of 1 allows at most 7 columns per object (range 2 * tolerance).
    Assert.InRange(plan.Count, 1, 13);
  }

  [Fact]
  public void Plan_Pyramid_FitsAndHasReasonableCount()
  {
    // Like: terrain level base rect=30 raise=30 smooth=0.5
    var points = Grid(-30, 30, -30, 30, (x, z) =>
    {
      var distance = Math.Max(Math.Abs(x), Math.Abs(z)) / 30f;
      var multiplier = (1f - distance) >= 0.5f ? 1f : (1f - distance) / 0.5f;
      return 30f + 30f * multiplier;
    });
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    // Roughly one object per 6 meters (twice the tolerance) of height.
    Assert.InRange(plan.Count, 1, 5);
  }

  [Fact]
  public void Plan_OnlyPointsOutsideToleranceNeedObjects()
  {
    // Right half is already close enough so no objects are needed there.
    var points = Grid(0, 19, 0, 9, (x, z) => 30f, (x, z) => x >= 10 ? 29f : 0f);
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    var heights = Replay(points, plan);
    foreach (var kvp in points.Where(kvp => BasePlanner.KeyX(kvp.Key) >= 10))
    {
      // Uncovered points keep their height (the compiler fixes the difference).
      Assert.InRange(Math.Abs(kvp.Value.Target - heights[kvp.Key]), 0f, Tolerance);
    }
  }

  [Fact]
  public void Plan_ObjectsNeverReachOutsideThePoints_ForRaggedShape()
  {
    // Every other column is missing (like random filtering).
    var points = Grid(0, 20, 0, 20, (x, z) => 40f);
    foreach (var key in points.Keys.ToList())
    {
      if (BasePlanner.KeyX(key) % 2 == 1) points.Remove(key);
    }
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    Assert.All(plan, d => Assert.Equal(0, d.Size));
  }

  [Fact]
  public void Plan_Cliff_SeparatesLevels()
  {
    // Left side is high, right side low. Neither fits in the same object.
    var points = Grid(0, 15, 0, 15, (x, z) => x < 8 ? 50f : 10f);
    var plan = BasePlanner.Plan(points, Tolerance);
    AssertFits(points, plan);
    Assert.All(plan, d => Assert.True(d.Height > 49f || d.Height < 11f));
  }

  [Theory]
  [InlineData(0.5f)]
  [InlineData(1f)]
  [InlineData(3f)]
  [InlineData(6f)]
  public void Plan_NoisyTerrain_AlwaysFits(float tolerance)
  {
    var random = new Random(1234);
    var points = Grid(0, 24, 0, 24, (x, z) => 30f + (float)(random.NextDouble() * 10 - 5));
    var plan = BasePlanner.Plan(points, tolerance);
    AssertFits(points, plan, tolerance);
  }

  [Fact]
  public void Plan_ZeroTolerance_StillFitsExactly()
  {
    var points = Grid(0, 5, 0, 5, (x, z) => x + z);
    var plan = BasePlanner.Plan(points, 0f);
    AssertFits(points, plan, 0f);
  }

  [Fact]
  public void Plan_HigherToleranceNeverNeedsMoreObjects_OnSlope()
  {
    var points = Grid(0, 30, 0, 30, (x, z) => 20f + x);
    var strict = BasePlanner.Plan(points, 1f).Count;
    var loose = BasePlanner.Plan(points, 4f).Count;
    Assert.True(loose <= strict);
  }

  [Fact]
  public void PlanAuto_FlatArea_UsesTheLowestToleranceAndOneObject()
  {
    var points = Grid(0, 40, 0, 40, (x, z) => 30f);
    var auto = BasePlanner.PlanAuto(points);
    Assert.Single(auto.Plan);
    Assert.Equal(BasePlanner.AutoMinTolerance, auto.Tolerance);
  }

  [Fact]
  public void PlanAuto_NothingToDo_IsEmpty()
  {
    var points = Grid(0, 10, 0, 10, (x, z) => 1f);
    Assert.Empty(BasePlanner.PlanAuto(points).Plan);
  }

  [Fact]
  public void PlanAuto_LargeNoise_RaisesToleranceBeyondTheNormalMaximum()
  {
    var random = new Random(7);
    var points = Grid(0, 40, 0, 40, (x, z) => 30f + (float)(random.NextDouble() * 12 - 6));
    var auto = BasePlanner.PlanAuto(points);
    Assert.True(auto.Tolerance > BasePlanner.AutoMaxTolerance);
    Assert.InRange(auto.Plan.Count, 1, 3);
    AssertFits(points, auto.Plan, auto.Tolerance);
  }

  [Fact]
  public void PlanAuto_RareSpikes_AreLeftToTheTerrainEdits()
  {
    var random = new Random(11);
    var points = Grid(0, 40, 0, 40, (x, z) =>
    {
      var roll = random.NextDouble();
      return 30f + (roll > 0.985 ? 8f : roll < 0.015 ? -8f : 0f);
    });
    var strict = BasePlanner.Plan(points, BasePlanner.AutoMinTolerance).Count;
    var auto = BasePlanner.PlanAuto(points);
    Assert.True(auto.Detail >= 0f);
    Assert.True(auto.Plan.Count < strict, $"{auto.Plan.Count} vs {strict}");
  }

  [Fact]
  public void PlanAuto_DetailOfTheOriginalGround_IsFollowedBySmoothedTargets()
  {
    // Ground with small bumps carried over to a slope.
    var random = new Random(3);
    var points = Grid(0, 40, 0, 40, (x, z) => 20f + x * 0.5f + (float)(random.NextDouble() * 2 - 1));
    var raw = BasePlanner.Plan(points, BasePlanner.AutoMaxTolerance).Count;
    var auto = BasePlanner.PlanAuto(points);
    Assert.True(auto.Plan.Count <= raw, $"{auto.Plan.Count} vs {raw}");
  }

  [Fact]
  public void PlanAuto_TooManyObjects_StopsEarlyAndStillReturns()
  {
    var random = new Random(5);
    var points = Grid(0, 60, 0, 60, (x, z) => 30f + (float)(random.NextDouble() * 40 - 20));
    var auto = BasePlanner.PlanAuto(points, 50);
    Assert.True(auto.Plan.Count > 50);
  }
}
