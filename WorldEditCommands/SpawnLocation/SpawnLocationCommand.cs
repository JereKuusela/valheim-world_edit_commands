using System;
using System.Linq;
using Data;
using ServerDevcommands;
using UnityEngine;

namespace WorldEditCommands;

public class SpawnLocationCommand
{
  public const string Name = "spawn_location";
  public SpawnLocationCommand()
  {
    SpawnLocationAutoComplete autoComplete = new();
    Helper.Command(Name, "Spawns locations", (args) =>
    {
      Helper.ArgsCheck(args, 2, "Missing location id.");
      var obj = ZoneSystem.instance;
      var name = args[1];
      var location = obj.GetLocation(ZdoHelper.Hash(name)) ?? throw new InvalidOperationException($"Can't find location {name}.");
      if (!location.m_prefab.IsValid)
        throw new InvalidOperationException($"Can't find prefab for location {name}.");
      var seed = UnityEngine.Random.Range(0, 99999);
      var dungeonSeed = int.MinValue;
      var relativeAngle = UnityEngine.Random.Range(0, 16) * 22.5f;
      var baseAngle = 0f;
      var relativePosition = Vector3.zero;
      var basePosition = Vector3.zero;
      var player = Player.m_localPlayer ? Player.m_localPlayer.transform : null;
      if (player)
      {
        basePosition = player.position;
        relativePosition = 2.0f * player.transform.forward;
        baseAngle = player.transform.rotation.eulerAngles.y;
      }
      var snap = true;
      var center = false;
      var undo = true;
      for (var i = 0; i < args.Args.Length; i++)
      {
        var split = args[i].Split('=');
        var argName = split[0].ToLower();
        if (argName == "center")
          center = true;
        if (i >= 2 && split.Length == 1 && argName == "noundo")
          undo = false;
        if (split.Length < 2) continue;
        if (argName == "seed")
          seed = Parse.Int(split[1], 0);
        if (argName == "dungeonseed")
          dungeonSeed = Parse.Int(split[1], 0);
        if (argName == "rot" || argName == "rotation")
          relativeAngle = Parse.Float(split[1], 0);
        if (argName == "pos" || argName == "position")
        {
          var coordinates = split[1].Split(',');
          relativePosition = Parse.VectorXZY(coordinates);
          snap = coordinates.Length < 3;
        }
        if (argName == "refrot" || argName == "refrotation")
        {
          baseAngle = Parse.Float(split[1], baseAngle);
        }
        if (argName == "from" || argName == "refpos")
        {
          basePosition = Parse.VectorXZY(split[1].Split(','), basePosition);
        }
      }
      var baseRotation = Quaternion.Euler(0f, baseAngle, 0f);
      var spawnPosition = basePosition;
      spawnPosition += baseRotation * Vector3.forward * relativePosition.x;
      spawnPosition += baseRotation * Vector3.right * relativePosition.z;
      spawnPosition += baseRotation * Vector3.up * relativePosition.y;
      var spawnRotation = baseRotation * Quaternion.Euler(0f, relativeAngle, 0f);
      if (center)
      {
        var radius = Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius);
        var zonePosition = ZoneSystem.GetZonePos(ZoneSystem.GetZone(spawnPosition));
        spawnPosition.x = Mathf.Clamp(spawnPosition.x, zonePosition.x - 32f + radius, zonePosition.x + 32f - radius);
        spawnPosition.z = Mathf.Clamp(spawnPosition.z, zonePosition.z - 32f + radius, zonePosition.z + 32f - radius);
      }
      if (snap && ZoneSystem.instance.FindFloor(spawnPosition, out var value))
        spawnPosition.y = value;

      DungeonGenerator.m_forceSeed = dungeonSeed;
      void Spawn() => ZoneSystem.instance.SpawnLocation(location, seed, spawnPosition, spawnRotation, ZoneSystem.SpawnMode.Full, []);
      if (undo) UndoHelper.Run(Spawn);
      else Spawn();
      args.Context.AddString("Spawned: " + name + " at " + Helper.PrintVectorXZY(spawnPosition));
    });
  }
}
