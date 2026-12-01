using System;
using System.Collections.Generic;
using ServerDevcommands;
namespace WorldEditCommands;
using NamedOptionsFetchers = Dictionary<string, Func<int, List<string>>>;
public class SharedObjectAutoComplete
{
  public static List<string> VisualAutoComplete(string name, int index)
  {
    if (index == 0) return ParameterInfo.ItemIds;
    if (index == 1) return ParameterInfo.Create($"{name}=id,<color=yellow>integer</color> | Item variant for items that have multiple variants.");
    return ParameterInfo.None;
  }

  public static NamedOptionsFetchers WithSharedFetchers(NamedOptionsFetchers fetchers)
  {
    NamedOptionsFetchers baseFetchers = new() {
      {
        "baby", index => ParameterInfo.Flag("Baby", "Disables the growth of offspring.")
      },
      {
        "persist", index => index == 0 ? ParameterInfo.Create("persist=<color=yellow>true/false</color>", "Sets if the object is saved to the world file. Use without = to enable.") : ParameterInfo.None
      },
      {
        "distant", index => index == 0 ? ParameterInfo.Create("distant=<color=yellow>true/false</color>", "Sets if the object is loaded from further distance than normally. Use without = to enable.") : ParameterInfo.None
      },
      {
        "left_hand",
        index => VisualAutoComplete("left_hand", index)
      },
      {
        "right_hand",
        index => VisualAutoComplete("right_hand", index)
      },
      {
        "helmet",
        index => VisualAutoComplete("helmet", index)
      },
      {
        "chest",
        index => VisualAutoComplete("chest", index)
      },
      {
        "shoulders",
        index => VisualAutoComplete("shoulders", index)
      },
      {
        "legs",
        index => VisualAutoComplete("legs", index)
      },
      {
        "utility",
        index => VisualAutoComplete("utility", index)
      },
      {
        "durability",
        index => index == 0 ? ParameterInfo.Create("durability", "number", "Sets current durability/health (+ maximum health for creatures).") : ParameterInfo.None
      },
      {
        "health",
        index => index == 0 ? ParameterInfo.CreateWithMinMax("health", "number", "Sets current durability/health (+ maximum health for creatures).") : ParameterInfo.None
      },
      {
        "damage",
        index => index == 0 ? ParameterInfo.CreateWithMinMax("damage", "number", "Sets the damage multiplier.") : ParameterInfo.None
      },
      {
        "ammo",
        index => index == 0 ? ParameterInfo.CreateWithMinMax("ammo", "number", "Sets the amount of ammo.") : ParameterInfo.None
      },
      {
        "ammoType",
        index => index == 0 ? ParameterInfo.ItemIds : ParameterInfo.None
      },
      {
        "stars",
        index => index == 0 ? ParameterInfo.Create("stars", "integer", "Sets creature stars.") : ParameterInfo.None
      },
      {
        "level",
        index => index == 0 ? ParameterInfo.Create("level", "integer", "Sets creature and item level.") : ParameterInfo.None
      },
      {
        "model",
        index => index == 0 ? ParameterInfo.Create("model", "integer", "Sets the creature model (0 for male, 1 for female).") : ParameterInfo.None
      },
      {
        "scale",
        index => ParameterInfo.Scale("scale", "Scaling for objects that support it", index)
      },
      {
        "field",
        index => index == 0 ? FieldAutoComplete.GetComponents() : index == 1 ? FieldAutoComplete.GetFields() : FieldAutoComplete.GetTypes(index - 2)
      },
      {
        "f",
        index => index == 0 ? FieldAutoComplete.GetComponents() : index == 1 ? FieldAutoComplete.GetFields() : FieldAutoComplete.GetTypes(index - 2)
      },
      {
        "par", index => index == 0 ? DataAutoComplete.GetDataParameters() : ParameterInfo.Create("par=key,<color=yellow>value</color>", "Value of the parameter.")
      }
    };
    foreach (var kvp in fetchers) baseFetchers[kvp.Key] = kvp.Value;
    return baseFetchers;
  }
}
