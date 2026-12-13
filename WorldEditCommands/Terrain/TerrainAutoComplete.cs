using System;
using System.Collections.Generic;
using System.Linq;
using ServerDevcommands;
namespace WorldEditCommands;

public class TerrainAutoComplete
{
  public List<string> NamedParameters;
  public TerrainAutoComplete()
  {
    var paints = TerrainCommand.Paints.Keys.ToList();
    paints.Sort();
    Dictionary<string, Func<int, List<string>>> fetchers = new() {
      { "chance", index => ParameterInfo.Create("chance=<color=yellow>number</color> (from 0.0 to 1.0)", "Chance of the operation being applied to a node.")},
      {
        "reset",
        index => ParameterInfo.Flag("Reset", "Resets terrain changes.")
      },
      {
        "void",
        index => ParameterInfo.Flag("Void", "Removes all terrain.")
      },
      {
        "base",
        index => index == 0 ? ParameterInfo.Create("base=<color=yellow>meters</color>/<color=yellow>auto</color>", "Moves the terrain past the dig limit using terrain modifiers. The value is the maximum difference left for the regular terrain. Without a value (or auto), picks it automatically (3 to 7).") : ParameterInfo.None
      },
      {
        "blockcheck",
        index => index == 0 ? ParameterInfo.Create("blockcheck=<color=yellow>inverse</color>/<color=yellow>off</color>/<color=yellow>on</color>", "When <color=yellow>on</color>, excludes terrain under structures. When <color=yellow>inverse</color>, only includes terrain under structures. Use without = to enable.") : ParameterInfo.None
      },
      {
        "rect",
        index => {
          if (index == 0) return ParameterInfo.Create("rect=<color=yellow>size</color> or rect=<color=yellow>width</color>,depth", "Size of the included terrain (rectangle). Use without = to use half of the distance to <color=yellow>to</color>.");
          if (index == 1) return ParameterInfo.Create("rect=width,<color=yellow>depth</color>", "Size of the included terrain (rectangle).");
          return ParameterInfo.None;
        }
      },
      {
        "min",
        index => index == 0 ? ParameterInfo.Create("min", "y", "Raises terrain below the given y coordinate to the y coordinate.") : ParameterInfo.None
      },
      {
        "max",
        index => index == 0 ? ParameterInfo.Create("max", "y", "Lowers terrain above the given y coordinate to the y coordinate.") : ParameterInfo.None
      },
      {
        "angle",
        index => index == 0 ? ParameterInfo.Create("angle=<color=yellow>number</color>/<color=yellow>n</color>/<color=yellow>ne</color>/<color=yellow>e</color>/<color=yellow>se</color>/<color=yellow>s</color>/<color=yellow>sw</color>/<color=yellow>w</color>/<color=yellow>nw</color> (from 0 to 360)", "Direction of the shape. Use <color=yellow>last</color> for the angle of the previous terrain command.") : ParameterInfo.None
      },
      {
        "circle",
        index => index == 0 ? ParameterInfo.Create("circle=<color=yellow>number</color>", "Radius of the included terrain. Use without = to use half of the distance to <color=yellow>to</color>.") : ParameterInfo.None
      },
      {
        "offset",
        index => ParameterInfo.FRU("offset", "Position of the center", index)
      },
      {
        "from",
        index => ParameterInfo.XZY("from", "Overrides the player position. Use <color=yellow>last</color> for the center of the previous terrain command", index)
      },
      {
        "to",
        index => ParameterInfo.XZY("to", "Determines the angle and circle/rect distance", index)
      },
      {
        "point",
        index => ParameterInfo.XZY("point", "Adds a point to the path. Can be used multiple times (shorthand <color=yellow>p</color>)", index)
      },
      {
        "p",
        index => ParameterInfo.XZY("p", "Adds a point to the path. Can be used multiple times", index)
      },
      {
        "path",
        index => ParameterInfo.Flag("Path", "Affects terrain along straight lines between the points. Width is set with <color=yellow>circle</color> (round ends) or <color=yellow>rect</color> (flat ends).")
      },
      {
        "arc",
        index => ParameterInfo.Flag("Arc", "Like <color=yellow>path</color> but connects the points with circular arcs.")
      },
      {
        "curve",
        index => ParameterInfo.Flag("Curve", "Like <color=yellow>path</color> but connects the points with a smooth curve.")
      },
      {
        "step",
        index => ParameterInfo.FRU("step", "Offset based on radius", index)
      },
      {
        "smooth",
        index => index == 0 ? ParameterInfo.Create("smooth=<color=yellow>number</color> (from 0.0 to 1.0)", "Higher values smoothen the effect near edges.") : ParameterInfo.None
      },
      {
        "slope",
        index => {
          if (index == 0) return ParameterInfo.Create("slope=<color=yellow>meters</color>,angle", "Creates a slope with height difference of a given amount. Use without = to use the height difference to <color=yellow>to</color>.");
          if (index == 1) return ParameterInfo.Create("slope=meters,<color=yellow>angle</color>", "Changes the slope direction (added to the general angle).");
          return ParameterInfo.None;
        }
      },
      {
        "delta",
        index => index == 0 ? ParameterInfo.Create("delta", "meters", "Sets the terrain elevation difference from the original. Use without = to restore the original elevation.") : ParameterInfo.None
      },
      {
        "raise",
        index => index == 0 ? ParameterInfo.Create("raise", "meters", "Raises the terrain by a given amount.") : ParameterInfo.None
      },
      {
        "lower",
        index => index == 0 ? ParameterInfo.Create("lower", "meters", "Lowers the terrain by a given amount.") : ParameterInfo.None
      },
      {
        "level",
        index => index == 0 ? ParameterInfo.Create("level=<color=yellow>y</color>/<color=yellow>max</color>/<color=yellow>min</color>/<color=yellow>avg</color>", "Levels the terrain to a given y coordinate. <color=yellow>max</color>, <color=yellow>min</color> and <color=yellow>avg</color> (also with <color=yellow>_flat</color> suffix) use the highest, lowest or average height of the selected terrain. Use without = to level to the terrain height below the player (or to the path height with <color=yellow>path</color>).") : ParameterInfo.None
      },
      {
        "no_undo",
        index => ParameterInfo.Flag("No undo", "Adds the changes to the previous undo step instead of creating a new one.")
      },
      {
        "undo",
        index => ParameterInfo.Flag("Undo", "Restores the selected area from the previous undo step. The step stays in the undo history.")
      },
      {
        "altitude",
        index => ParameterInfo.Flag("Altitude", "Makes the y coordinates of <color=yellow>level</color>, <color=yellow>min</color>, <color=yellow>max</color> and <color=yellow>within</color> relative to the ocean level (y=30).")
      },
      {
        "within",
        index => index == 0 ? ParameterInfo.Create("within", "min-max", "Only includes terrain within the given y coordinate range.") : ParameterInfo.None
      },
      {
        "paint",
        index => {
          if (index == 0) return paints;
          if (index == 1) return ParameterInfo.Create("paint=dirt,<color=yellow>cultivated</color>,paved,vegetation", "Custom color (values from 0.0 to 1.0).");
          if (index == 2) return ParameterInfo.Create("paint=dirt,cultivated,<color=yellow>paved</color>,vegetation", "Custom color (values from 0.0 to 1.0).");
          if (index == 3) return ParameterInfo.Create("paint=dirt,cultivated,paved,<color=yellow>vegetation</color>", "Custom color (values from 0.0 to 1.0).");
          return ParameterInfo.None;
        }
      },
      {
        "id", index => ParameterInfo.Ids
      },
      {
        "ignore", index => ParameterInfo.Ids
      },
    };
    NamedParameters = [.. fetchers.Keys, "blockcheck=", "circle=", "delta=", "level=", "rect=", "slope="];
    NamedParameters.Sort();
    AutoComplete.Register(TerrainCommand.Name, index => NamedParameters, fetchers);
  }
}
