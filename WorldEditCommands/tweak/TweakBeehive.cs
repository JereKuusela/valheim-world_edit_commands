using System;
using System.Linq;
using ServerDevcommands;

namespace WorldEditCommands;

public class TweakBeehiveCommand : TweakCommand
{
  protected override string DoOperation(ZNetView view, string operation, string? value)
  {
    if (operation == "spawn")
      return TweakActions.Spawn(view, Hash.Spawn, value);
    if (operation == "spawnoffset")
      return TweakActions.SpawnOffset(view, value);
    if (operation == "coveroffset")
      return TweakActions.CoverOffset(view, value);
    if (operation == "biome")
      return TweakActions.Biome(view, value);
    if (operation == "name")
      return TweakActions.Name(view, value);
    if (operation == "textbiome")
      return TweakActions.TextBiome(view, value);
    if (operation == "textcheck")
      return TweakActions.TextCheck(view, value);
    if (operation == "textextract")
      return TweakActions.TextExtract(view, value);
    if (operation == "texthappy")
      return TweakActions.TextHappy(view, value);
    if (operation == "textsleep")
      return TweakActions.TextSleep(view, value);
    if (operation == "textspace")
      return TweakActions.TextSpace(view, value);
    throw new NotImplementedException();
  }
  protected override string DoOperation(ZNetView view, string operation, float? value)
  {
    if (operation == "speed")
      return TweakActions.Speed(view, value);
    if (operation == "maxcover")
      return TweakActions.MaxCover(view, value);
    throw new NotImplementedException();
  }

  protected override string DoOperation(ZNetView view, string operation, int? value)
  {
    if (operation == "maxamount")
      return TweakActions.MaxAmount(view, value);
    if (operation == "spawncondition")
      return TweakActions.SpawnCondition(view, value);
    throw new NotImplementedException();
  }

  protected override string DoOperation(ZNetView view, string operation, string[] value)
  {
    if (operation == "spawneffect")
      return TweakActions.SpawnEffect(view, value);
    throw new NotImplementedException();
  }

  public TweakBeehiveCommand()
  {
    Component = typeof(Beehive);
    ComponentName = "beehive";
    SupportedOperations.Add("maxamount", typeof(int));
    SupportedOperations.Add("maxcover", typeof(float));
    SupportedOperations.Add("spawncondition", typeof(int));
    SupportedOperations.Add("spawn", typeof(string));
    SupportedOperations.Add("speed", typeof(float));
    SupportedOperations.Add("biome", typeof(string));
    SupportedOperations.Add("name", typeof(string));
    SupportedOperations.Add("textbiome", typeof(string));
    SupportedOperations.Add("textcheck", typeof(string));
    SupportedOperations.Add("textextract", typeof(string));
    SupportedOperations.Add("texthappy", typeof(string));
    SupportedOperations.Add("textsleep", typeof(string));
    SupportedOperations.Add("textspace", typeof(string));
    SupportedOperations.Add("spawnoffset", typeof(string));
    SupportedOperations.Add("coveroffset", typeof(string));
    SupportedOperations.Add("spawneffect", typeof(string[]));

    AutoComplete.Add("maxamount", index => index == 0 ? ParameterInfo.Create("maxamount=<color=yellow>number</color>", "Maximum amount of stored items. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("maxcover", index => index == 0 ? ParameterInfo.Create("maxcover=<color=yellow>number</color>", "Coverage limit (from 0.0 to 1.0). Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("name", index => index == 0 ? ParameterInfo.Create("name=<color=yellow>text</color>", "Display name. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("textbiome", index => index == 0 ? ParameterInfo.Create("textbiome=<color=yellow>text</color>", "Text for wrong biome. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("textcheck", index => index == 0 ? ParameterInfo.Create("textcheck=<color=yellow>text</color>", "Text for checking the amount. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("textextract", index => index == 0 ? ParameterInfo.Create("textextract=<color=yellow>text</color>", "Text for taking the items. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("texthappy", index => index == 0 ? ParameterInfo.Create("texthappy=<color=yellow>text</color>", "Text when being happy. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("textsleep", index => index == 0 ? ParameterInfo.Create("textsleep=<color=yellow>text</color>", "Text when sleeping. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("textspace", index => index == 0 ? ParameterInfo.Create("textspace=<color=yellow>text</color>", "Text when covered. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("spawn", index => index == 0 ? ParameterInfo.ItemIds : ParameterInfo.None);
    AutoComplete.Add("biome", index => [.. Enum.GetNames(typeof(Heightmap.Biome))]);
    AutoComplete.Add("speed", index => index == 0 ? ParameterInfo.Create("speed=<color=yellow>number</color>", "Production speed in seconds. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("spawncondition", index => index == 0 ? ParameterInfo.Create("spawncondition=<color=yellow>flag</color>", "Sum up: 1 = produces also during the night. Use without = to reset.") : ParameterInfo.None);
    AutoComplete.Add("coveroffset", index => ParameterInfo.XZY("coveroffset", "Offset for calculating cover. Use without = to reset", index));
    AutoComplete.Add("spawnoffset", index => ParameterInfo.XZY("spawnoffset", "Offset for spawning items. Also sets the <color=yellow>spawneffect</color> position. Use without = to reset", index));
    AutoComplete.Add("spawneffect", index => TweakAutoComplete.Effect("spawneffect", index));
    Init("tweak_beehive", "Modify beehives");
  }
}

