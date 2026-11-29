using UnityEngine;
using ServerDevcommands;
namespace WorldEditCommands;

// Same rectangle semantics as the object selection: width and depth are half sizes, ranges make a frame.
public static class AreaShape
{
  public static bool InRect(Vector3 center, Vector3 position, float angle, Range<float> width, Range<float> depth)
  {
    var dx = position.x - center.x;
    var dz = position.z - center.z;
    var x = Mathf.Cos(angle) * dx - Mathf.Sin(angle) * dz;
    var z = Mathf.Sin(angle) * dx + Mathf.Cos(angle) * dz;
    return Helper.Within(width, depth, Mathf.Abs(x), Mathf.Abs(z));
  }

  public static Vector3 RandomInRect(float angle, Range<float> width, Range<float> depth)
  {
    float x = 0f, z = 0f;
    // Rejection sampling for frames.
    for (var i = 0; i < 100; i++)
    {
      x = UnityEngine.Random.Range(-width.Max, width.Max);
      z = UnityEngine.Random.Range(-depth.Max, depth.Max);
      if (Helper.Within(width, depth, Mathf.Abs(x), Mathf.Abs(z))) break;
    }
    return new Vector3(Mathf.Cos(angle) * x + Mathf.Sin(angle) * z, 0f, -Mathf.Sin(angle) * x + Mathf.Cos(angle) * z);
  }
}
