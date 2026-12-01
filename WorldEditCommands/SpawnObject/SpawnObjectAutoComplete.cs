using System.Collections.Generic;
using Data;
using ServerDevcommands;
namespace WorldEditCommands;

public class SpawnObjectAutoComplete : SharedObjectAutoComplete
{
  public List<string> NamedParameters;
  public SpawnObjectAutoComplete()
  {
    var fetchers = WithSharedFetchers(new() {
      {
        "data",
        index => DataLoading.DataKeys
      },
      {
        "crafterId",
        index => index == 0 ? ParameterInfo.Create("crafterId=<color=yellow>number</color>", "Sets the crafter player ID.") : ParameterInfo.None
      },
      {
        "hunt",
        index => index == 0 ? ParameterInfo.Create("hunt=<color=yellow>true/false</color>", "Sets is the creature in aggressive mode. Use without = to enable.") : ParameterInfo.None
      },
      {
        "tame",
        index => index == 0 ? ParameterInfo.Create("tame=<color=yellow>true/false</color>", "Sets is the creature tamed. Use without = to enable.") : ParameterInfo.None
      },
      {
        "name",
        index => index == 0 ? ParameterInfo.Create("name", "string", "Name for tameable creatures.") : ParameterInfo.None
      },
      {
        "crafter",
        index => index == 0 ? ParameterInfo.Create("crafter", "string", "Crafter for items.") : ParameterInfo.None
      },
      {
        "variant",
        index => index == 0 ? ParameterInfo.CreateWithMinMax("variant", "integer", "Variant for items.") : ParameterInfo.None
      },
      {
        "amount",
        index => index == 0 ? ParameterInfo.CreateWithMinMax("amount", "integer", "Amount of spawned objects.") : ParameterInfo.None
      },
      {
        "pos",
        index => ParameterInfo.FRU("pos", "Offset from the player position", index)
      },
      {
        "to",
        index => ParameterInfo.XZY("to", "End position for multiple objects", index)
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
        "rot",
        index => ParameterInfo.YawRollPitch("rot", "Rotation from the player rotation", index)
      },
      {
        "refRot",
        index => ParameterInfo.YawRollPitch("refRot", "Overrides the player rotation", index)
      },
      {
        "rect",
        index => {
          if (index == 0) return ParameterInfo.Create("rect=<color=yellow>size</color> or rect=<color=yellow>width</color>,depth", "Spawns inside a rectangle (half sizes). Ranges make a frame.");
          if (index == 1) return ParameterInfo.Create("rect=width,<color=yellow>depth</color>", "Spawns inside a rectangle (half sizes).");
          return ParameterInfo.None;
        }
      },
      {
        "angle",
        index => index == 0 ? ParameterInfo.Create("angle=<color=yellow>degrees</color>", "Direction of the rectangle when used with <color=yellow>rect</color>.") : ParameterInfo.None
      },
      {
        "circle",
        index => index == 0 ? ParameterInfo.Create("circle=<color=yellow>number</color>", "Maximum spawn distance when spawning multiple objects. Default is 0.5 meters for each additional object.") : ParameterInfo.None
      },
      {
        "radius",
        index => index == 0 ? ParameterInfo.Create("radius=<color=yellow>number</color>", "Maximum spawn distance when spawning multiple objects. Default is 0.5 meters for each additional object.") : ParameterInfo.None
      },
    });
    NamedParameters = [.. fetchers.Keys, "distant=", "hunt=", "persist=", "tame="];
    NamedParameters.Sort();
    AutoComplete.Register(SpawnObjectCommand.Name, index => index == 0 ? ParameterInfo.ObjectIds : NamedParameters, fetchers);
  }
}
