using System;
using System.Collections.Generic;
using System.Linq;
using ServerDevcommands;
using UnityEngine;
namespace WorldEditCommands;

public class TerrainParameters
{
  public Vector3 Position = Vector3.zero;
  public Vector3 Offset = Vector3.zero;
  public Vector3 Step = Vector3.zero;
  public float Size = 0f;
  public Range<float>? Radius;
  public Range<float>? Width;
  public Range<float>? Depth;
  public string[] IncludedIds = [];
  public string[] ExcludedIds = [];
  public float Angle = 0f;
  public float? Set;
  public bool Reset = false;
  public bool Void = false;
  public float? Delta;
  public float SeaLevel = 0f;
  public float? Level;
  public float? Min;
  public float? Max;
  public float Smooth = 0;
  public float? Slope;
  public float SlopeAngle = 0f;
  public string Paint = "";
  public bool FixedPosition = false;
  public bool FixedAngle = false;
  public BlockCheck BlockCheck = BlockCheck.Off;
  public Range<float>? Within;
  public float Chance = 1f;
  public bool Path = false;
  public bool Arc = false;
  public bool Curve = false;
  // Sampled points of each requested path operation.
  public List<List<Vector3>>? Paths;
  public Range<float>? PathRadius;
  public bool LevelToPath = false;
  public bool Base = false;
  public float? BaseTolerance;
  public LevelMode LevelMode = LevelMode.Value;
  public bool NoUndo = false;
  public bool UndoOnly = false;
  // Center and angle of the previous terrain command (for from=last and angle=last).
  public static Vector3? LastPosition;
  public static float? LastAngle;

  public TerrainParameters(Terminal.ConsoleEventArgs args)
  {
    if (Player.m_localPlayer)
    {
      var precision = Mathf.PI / 4f;
      Position = Player.m_localPlayer.transform.position;
      Angle = precision * Mathf.Round(Player.m_localPlayer.transform.rotation.eulerAngles.y / 45f);
    }
    ParseArgs(args.Args);
  }

  private static bool IsLast(string value) => value == "last";

  private float ParseAngle(string value)
  {
    if (IsLast(value))
      return LastAngle ?? throw new InvalidOperationException("No previous terrain command to use <color=yellow>angle=last</color>.");
    float angle;
    if (value == "n") angle = 0f;
    else if (value == "ne") angle = 45f;
    else if (value == "e") angle = 90f;
    else if (value == "se") angle = 135f;
    else if (value == "s") angle = 180f;
    else if (value == "sw") angle = 225;
    else if (value == "w") angle = 270f;
    else if (value == "nw") angle = 315;
    else angle = Parse.Float(value, 0f);
    angle *= Mathf.PI / 180f;
    return angle;
  }

  protected void ParseArgs(string[] args)
  {
    var useGroundHeight = true;
    foreach (var arg in args)
    {
      var split = arg.Split('=');
      var name = split[0].ToLower();
      if (name == "altitude")
        SeaLevel = ZoneSystem.instance.m_waterLevel;
      if (split.Length < 2) continue;
      var value = split[1].ToLower();
      if (name == "from")
      {
        FixedPosition = true;
        if (IsLast(value))
        {
          Position = LastPosition ?? throw new InvalidOperationException("No previous terrain command to use <color=yellow>from=last</color>.");
          useGroundHeight = false;
        }
        else
        {
          useGroundHeight = Parse.Split(value).Length < 3;
          Position = Parse.VectorXZY(Parse.Split(value));
        }
      }
    }
    if (useGroundHeight)
    {
      if (ZoneSystem.instance.IsZoneLoaded(Position))
        Position.y = ZoneSystem.instance.GetGroundHeight(Position);
      else
      {
        throw new InvalidOperationException("Unable to find the ground height. Use <color=yellow>from</color> with the y coordinate.");
      }
    }
    foreach (var arg in args)
    {
      var split = arg.Split('=');
      var name = split[0].ToLower();
      if (name == "reset")
        Reset = true;
      if (name == "void")
        Void = true;
      if (name == "base")
        Base = true;
      if (name == "no_undo")
        NoUndo = true;
      if (name == "undo")
        UndoOnly = true;
      if (name == "delta")
        Set = 0f;
      if (name == "level")
      {
        Level = Position.y;
        LevelToPath = true;
      }
      if (name == "path")
        Path = true;
      if (name == "arc")
        Arc = true;
      if (name == "curve")
        Curve = true;
      if (name == "blockcheck")
        BlockCheck = BlockCheck.On;
      if (name == "circle")
        Radius = new(0f);
      if (name == "rect")
      {
        Width = new(0f);
        Depth = new(0f);
      }
      if (name == "slope")
      {
        Slope = 0f;
      }
      if (split.Length < 2) continue;
      var value = split[1].ToLower();
      var values = Parse.Split(value);
      if (name == "chance")
      {
        var range = Parse.FloatRange(value, 1f);
        Chance = Helper.RandomValue(range);
      }
      if (name == "base")
        BaseTolerance = value == "auto" ? null : Mathf.Max(0f, Parse.Float(value, 3f));
      if (name == "id") IncludedIds = values;
      if (name == "ignore") ExcludedIds = values;
      if (name == "circle")
        Radius = Parse.FloatRange(value, 0f);
      if (name == "rect")
      {
        var size = Parse.ScaleRange(value);
        Width = new(size.Min.x, size.Max.x);
        Depth = new(size.Min.z, size.Max.z);
      }
      if (name == "paint")
        Paint = value;
      if (name == "angle")
      {
        FixedAngle = true;
        Angle = ParseAngle(value);
      }
      if (name == "delta")
        Set = Parse.Float(value, 0f);
      if (name == "min")
        Min = Parse.Float(value, float.MinValue) + SeaLevel;
      if (name == "max")
        Max = Parse.Float(value, float.MaxValue) + SeaLevel;
      if (name == "raise")
        Delta = Parse.Float(value, 0f);
      if (name == "lower")
        Delta = -Parse.Float(value, 0f);
      if (name == "smooth")
        Smooth = Parse.Float(value, 0f);
      if (name == "slope")
      {
        Slope = Parse.Float(values, 0, 0f);
        if (values.Length > 1) SlopeAngle = ParseAngle(values[1]);
      }
      if (name == "offset")
        Offset = Parse.VectorZXY(values);
      if (name == "within")
      {
        var within = Parse.FloatRange(value);
        Within = new(within.Min + SeaLevel, within.Max + SeaLevel);
      }
      if (name == "level")
      {
        // Level is the offset to the calculated height (used by step with slope).
        if (TryParseLevelMode(value)) Level = 0f;
        else Level = Parse.Float(value, Position.y - SeaLevel) + SeaLevel;
        LevelToPath = false;
      }
      if (name == "step")
        Step = Parse.VectorZXY(values);
      if (name == "blockcheck")
      {
        if (value == "on") BlockCheck = BlockCheck.On;
        else if (value == "inverse") BlockCheck = BlockCheck.Inverse;
        else if (value == "off") BlockCheck = BlockCheck.Off;
        else throw new InvalidOperationException($"Invalid value {value} for blockcheck.");
      }
    }
    if (Path || Arc || Curve)
      HandlePath(args);
    else
      HandleTo(args);
    if (SeaLevel != 0f && LevelToPath)
      throw new InvalidOperationException("<color=yellow>altitude</color> can't be used with <color=yellow>level</color> without a value.");
    if (Base && Reset)
      throw new InvalidOperationException("<color=yellow>base</color> can't be used with <color=yellow>reset</color>.");
    if (UndoOnly && (Set.HasValue || Reset || Void || Delta.HasValue || Level.HasValue || Min.HasValue || Max.HasValue || Slope.HasValue || Paint != "" || Base))
      throw new InvalidOperationException("<color=yellow>undo</color> can't be used with other terrain changes.");
    if (UndoOnly && NoUndo)
      throw new InvalidOperationException("<color=yellow>undo</color> can't be used with <color=yellow>no_undo</color>.");
    if (Radius != null && Depth != null)
      throw new InvalidOperationException($"<color=yellow>circle</color> and <color=yellow>rect</color> parameters can't be used together.");

    if (Radius == null && Depth == null)
      throw new InvalidOperationException($"<color=yellow>circle</color> or <color=yellow>rect</color> parameter must be used.");
    if (Radius != null) Size = Radius.Max;
    if (Depth != null && Width != null) Size = Mathf.Max(Depth.Max, Width.Max);
    if (Paths != null)
    {
      if (Slope.HasValue)
        throw new InvalidOperationException("<color=yellow>slope</color> can't be used with <color=yellow>path</color>. Use <color=yellow>level</color> to follow the path height.");
      PathRadius = Radius ?? Width!;
      var all = Paths.SelectMany(path => path).ToList();
      var min = all[0];
      var max = all[0];
      foreach (var point in all)
      {
        min = Vector3.Min(min, point);
        max = Vector3.Max(max, point);
      }
      Position = (min + max) / 2f;
      Size = Utils.DistanceXZ(min, max) / 2f + PathRadius.Max;
      return;
    }
    if (Step != Vector3.zero)
    {
      var width = Size;
      var depth = Size;
      if (Width != null) width = Width.Max;
      if (Depth != null) depth = Depth.Max;
      Offset.x += Step.x * width * 2;
      Offset.z += Step.z * depth * 2;
      if (Slope.HasValue)
      {
        Offset.y = Slope.Value * (Step.z + Step.y);
        // Remove half to level at start of the slope (more intuitive for the users).
        if (Level.HasValue) Level += Offset.y - 0.5f * Slope.Value;
      }
    }
    if (Offset != Vector3.zero)
    {
      var original = Offset;
      Offset.x = Mathf.Cos(Angle) * original.x + Mathf.Sin(Angle) * original.z;
      Offset.z = Mathf.Cos(Angle) * original.z - Mathf.Sin(Angle) * original.x;
      Position += Offset;
    }
    if (Base)
    {
      // Terrain modifiers are centered on a vertex so a symmetric selection fits a single object.
      Position.x = Mathf.Round(Position.x);
      Position.z = Mathf.Round(Position.z);
      Width = Expand(Width);
      Depth = Expand(Depth);
      Radius = Expand(Radius);
    }
    // Circle doesn't use the angle so the slope needs both.
    if (Radius != null) SlopeAngle += Angle;
  }

  private bool TryParseLevelMode(string value)
  {
    if (value == "max") LevelMode = LevelMode.Max;
    else if (value == "min") LevelMode = LevelMode.Min;
    else if (value == "avg") LevelMode = LevelMode.Avg;
    else return false;
    return true;
  }

  private static Range<float>? Expand(Range<float>? range)
  {
    if (range == null) return null;
    // Min == Max means no inner limit.
    return range.Min == range.Max ? new(range.Max + 0.001f) : new(range.Min, range.Max + 0.001f);
  }

  private void HandlePath(string[] args)
  {
    List<Vector3> points = [];
    foreach (var arg in args)
    {
      var split = arg.Split('=');
      if (split.Length < 2) continue;
      var name = split[0].ToLower();
      if (name != "point" && name != "p") continue;
      var values = Parse.Split(split[1].ToLower());
      var point = Parse.VectorXZY(values);
      if (values.Length < 3)
      {
        if (ZoneSystem.instance.IsZoneLoaded(point))
          point.y = ZoneSystem.instance.GetGroundHeight(point);
        else
          throw new InvalidOperationException($"Unable to find the ground height. Use <color=yellow>{name}</color> with the y coordinate.");
      }
      points.Add(point);
    }
    if (points.Count < 2)
      throw new InvalidOperationException("<color=yellow>path</color> requires at least two points. Use <color=yellow>point</color> (or <color=yellow>p</color>) parameters.");
    Paths = [];
    if (Path) Paths.Add(TerrainPath.Sample(points, PathMode.Line));
    if (Arc) Paths.Add(TerrainPath.Sample(points, PathMode.Arc));
    if (Curve) Paths.Add(TerrainPath.Sample(points, PathMode.Curve));
  }

  private void HandleTo(string[] args)
  {
    foreach (var arg in args)
    {
      var split = arg.Split('=');
      var name = split[0].ToLower();
      if (split.Length < 2) continue;
      var value = split[1].ToLower();
      if (name == "to")
      {
        var to = Parse.VectorXZY(Parse.Split(value));

        if (Slope == 0 && Parse.Split(value).Length < 3)
        {
          if (ZoneSystem.instance.IsZoneLoaded(to))
            to.y = ZoneSystem.instance.GetGroundHeight(to);
          else
            throw new InvalidOperationException("Unable to find the ground height. Use <color=yellow>to</color> with the y coordinate.");
        }
        var distance = Utils.DistanceXZ(Position, to);
        if (Radius != null) Radius = new(distance / 2f);
        if (Width?.Max == 0f) Width = new(distance / 2f);
        if (Depth != null) Depth = new(distance / 2f);
        FixedAngle = true;
        Angle = Vector3.SignedAngle(Vector3.forward, Utils.DirectionXZ(to - Position), Vector3.up) * Mathf.PI / 180f;
        Position.x = (Position.x + to.x) / 2f;
        Position.z = (Position.z + to.z) / 2f;
        if (Slope.HasValue)
        {
          if (Slope == 0)
            Slope = to.y - Position.y;
          Position.y += Slope.Value / 2f;
        }
      }
    }
  }
}
