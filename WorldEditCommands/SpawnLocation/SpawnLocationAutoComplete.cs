using System;
using System.Collections.Generic;
using ServerDevcommands;
namespace WorldEditCommands;
public class SpawnLocationAutoComplete
{
  public List<string> NamedParameters;
  public SpawnLocationAutoComplete()
  {
    Dictionary<string, Func<int, List<string>>> fetchers = new() {
      {
        "seed",
        index => index == 0 ? ParameterInfo.Create("seed", "integer", "Sets the location appearance (if randomized).") : ParameterInfo.None
      },
      {
        "dungeonSeed",
        index => index == 0 ? ParameterInfo.Create("dungeonSeed", "integer", "Sets the room layout for the next dungeon.") : ParameterInfo.None
      },
      {
        "pos",
        index => ParameterInfo.FRU("pos", "Offset from the player / reference position", index)
      },
      {
        "from",
        index => ParameterInfo.XZY("from", "Overrides the reference position (player's position)", index)
      },
      {
        "rot",
        index => index == 0 ? ParameterInfo.Create("rot", "degrees", "Sets the location rotation. Randomized by default.") : ParameterInfo.None
      },
      {
        "center",
        index => ParameterInfo.Flag("Center", "Moves the location inside its zone (like the base game).")
      },
      {
        "noundo",
        index => ParameterInfo.Flag("noundo", "Spawns without adding an undo action.")
      },
      {
        "refRot",
        index => index == 0 ? ParameterInfo.Create("refRot", "degrees", "Overrides the reference rotation (player's rotation).") : ParameterInfo.None
      }
    };
    NamedParameters = [.. fetchers.Keys];
    NamedParameters.Sort();
    AutoComplete.Register(SpawnLocationCommand.Name, index => index == 0 ? ParameterInfo.LocationIds : NamedParameters, fetchers);
  }
}

