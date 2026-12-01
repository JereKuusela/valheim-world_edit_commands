using System;
using System.Collections.Generic;
using Data;
using ServerDevcommands;
namespace WorldEditCommands;
using NamedOptionsFetchers = Dictionary<string, Func<int, List<string>>>;
public class TweakAutoComplete
{
  public List<string> NamedParameters = [];
  public static NamedOptionsFetchers WithFilters(NamedOptionsFetchers fetchers)
  {
    NamedOptionsFetchers baseFetchers = new() {
      {
        "type", index => ParameterInfo.Components
      },
      {
        "connect", index => ParameterInfo.Create("connect=<color=yellow>id1,id2,...</color>", "Includes connected structures with the given ids. Use without = to include entire structures.")
      },
      {
        "force", index => ParameterInfo.Flag("Force", "Sets the component if missing.")
      },
      {
        "id", index => ParameterInfo.Ids
      },
      {
        "ignore", index => ParameterInfo.Ids
      },
      {
        "center",
        index => ParameterInfo.XZY("center", "Overrides the player position", index)
      },
      {
        "from",
        index => ParameterInfo.XZY("from", "Overrides the player position", index)
      },
      {
        "rect",
        index => {
          if (index == 0) return ParameterInfo.Create("rect=<color=yellow>size</color> or rect=<color=yellow>width</color>,depth", "Area of affected objects.");
          if (index == 1) return ParameterInfo.Create("rect=width,<color=yellow>depth</color>", "Area of affected objects.");
          return ParameterInfo.None;
        }
      },
      {
        "angle",
        index => index == 0 ? ParameterInfo.Create("angle=<color=yellow>degrees</color>", "Direction of the rectangle when used with <color=yellow>rect</color>.") : ParameterInfo.None
      },
      {
        "circle",
        index => index == 0 ? ParameterInfo.Create("circle=<color=yellow>number</color>", "Radius of affected objects.") : ParameterInfo.None
      },
      {
        "radius",
        index => index == 0 ? ParameterInfo.Create("radius=<color=yellow>number</color>", "Radius of affected objects.") : ParameterInfo.None
      },
      {
        "chance",
        index => index == 0 ? ParameterInfo.Create("chance=<color=yellow>number</color>", "Chance to affect the object (from 0.0 to 1.0).") : ParameterInfo.None
      },
      {
        "match", index => index == 0 ? DataLoading.DataKeys : ParameterInfo.None
      },
      {
        "unmatch", index => index == 0 ? DataLoading.DataKeys : ParameterInfo.None
      },
      {
        "filter", DataAutoComplete.Filter
      },
      {
        "par", index => index == 0 ? DataAutoComplete.GetDataParameters() : ParameterInfo.Create("par=key,<color=yellow>value</color>", "Value of the parameter.")
      },
    };
    foreach (var kvp in fetchers) baseFetchers[kvp.Key] = kvp.Value;
    return baseFetchers;
  }

  public static List<string> Effect(string name, int index)
  {
    if (index == 0) return ParameterInfo.Ids;
    if (index == 1) return ParameterInfo.Create($"{name}=id,<color=yellow>flag</color>", "1 = random rotation");
    return ParameterInfo.Create($"For additional entries, add more <color=yellow>{name}=...</color> parameters.");
  }
  public static List<string> EffectFull(string name, int index)
  {
    if (index == 0) return ParameterInfo.Ids;
    if (index == 1) return ParameterInfo.Create($"{name}=id,<color=yellow>flag</color>,variant,childTransform", "Sum up: 1 = random rotation, 2 = inherit rotation, 4 = allow scaling, 8 = inherit scale, 16 = attach to the provided object.");
    if (index == 2) return ParameterInfo.Create($"{name}=id,flag,<color=yellow>variant</color>,childTransform", "Variant number (very rarely needed).");
    if (index == 3) return ParameterInfo.Create($"{name}=id,flag,variant,<color=yellow>childTransform</color>", "Name of the transformation to attach.");
    return ParameterInfo.Create($"For additional entries, add more <color=yellow>{name}=...</color> parameters.");
  }
}
