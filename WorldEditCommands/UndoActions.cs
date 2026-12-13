using System;
using System.Collections.Generic;
using System.Linq;
using Data;
using HarmonyLib;
using ServerDevcommands;
using UnityEngine;
namespace WorldEditCommands;

public class UndoHelper
{
  // Dictionary is needed because there can be multiple edits on the same object.
  private static readonly Dictionary<ZDOID, EditData> EditedInfo = [];
  private static readonly List<RemoveData> RemovedInfo = [];
  // Collect actual ZDOs in case they get modified after being spawned.
  private static readonly List<ZDO> SpawnedInfo = [];
  private static readonly List<UndoTerrain> TerrainInfo = [];
  // Appends the changes to the previous undo step instead of creating a new one.
  public static bool MergeWithPrevious = false;
  public static void BeginAction()
  {
    SubStack = 0;
    MergeWithPrevious = false;
    AddedZDOs.Track = true;
    EditedInfo.Clear();
    RemovedInfo.Clear();
    SpawnedInfo.Clear();
    TerrainInfo.Clear();
  }
  public static List<ZDO> GetSpawned() => SpawnedInfo;
  // Ensures the action is always closed so that tracking doesn't leak on errors.
  public static void Run(Action action)
  {
    BeginAction();
    try
    {
      action();
    }
    finally
    {
      EndAction();
    }
  }
  // Bit of a hack in case of nested actions.
  // Normally using the stack should be avoided because exceptions would leave it in an inconsistent state.
  private static int SubStack = 0;
  public static void BeginSubAction()
  {
    if (SubStack == 0) BeginAction();
    SubStack++;
  }
  public static void EndSubAction()
  {
    SubStack--;
    if (SubStack == 0) EndAction();
  }
  public static void AddRemoveAction(ZDO zdo)
  {
    RemovedInfo.Add(new(zdo));
    EditedInfo.Remove(zdo.m_uid);
  }
  public static void AddSpawnAction(ZDO zdo)
  {
    SpawnedInfo.Add(zdo);
  }
  // Recreated objects are edits, not spawns.
  public static void RemoveSpawnAction(ZDO zdo)
  {
    SpawnedInfo.Remove(zdo);
  }

  public static void AddTerrainAction(Dictionary<Vector3, TerrainUndoData> before, Dictionary<Vector3, TerrainUndoData> after, Vector3 position, float radius)
  {
    TerrainInfo.Add(new(before, after, position, radius));
  }

  public static void AddEditAction(ZNetView view) => AddEditAction(view.GetZDO());

  public static void AddEditAction(ZDO zdo)
  {
    if (zdo.GetPrefab() == Hash.Player) return;
    if (EditedInfo.ContainsKey(zdo.m_uid)) return;
    EditedInfo[zdo.m_uid] = new EditData(zdo);
  }
  public static void RefreshEditAction(ZDOID original, ZDO zdo)
  {
    var entry = EditedInfo[original];
    entry.Original = zdo;
    EditedInfo[zdo.m_uid] = entry;
    EditedInfo.Remove(original);
    RemoveSpawnAction(zdo);
  }
  public static void EndAction()
  {
    SubStack = 0;
    AddedZDOs.Track = false;
    if (EditedInfo.Count == 0 && RemovedInfo.Count == 0 && SpawnedInfo.Count == 0 && TerrainInfo.Count == 0) return;
    foreach (var data in EditedInfo.Values)
      data.Update();
    // Someone reported null reference error related to spawn action.
    // So there is a check to not get blamed for it.
    UndoData[] undoData = [.. EditedInfo.Values, .. RemovedInfo, .. SpawnedInfo.Where(zdo => zdo != null && zdo.IsValid()).Select(s => new SpawnData(s))];
    if (undoData.Length == 0 && TerrainInfo.Count == 0) return;
    if (MergeWithPrevious && UndoManager.Peek() is UndoAction previous)
    {
      UndoManager.DiscardRedo();
      previous.Append(undoData, TerrainInfo);
      return;
    }
    UndoAction action = new(undoData, TerrainInfo);
    UndoManager.Add(action);
  }
  public static void Place(FakeZDO zdo)
  {
    var prefab = ZNetScene.instance.GetPrefab(zdo.Prefab);
    if (!prefab) throw new InvalidOperationException("Error: Prefab not found.");
    ZNetView.m_initZDO = zdo.Create();
    Regenerated[zdo.Id] = ZNetView.m_initZDO.m_uid;
    zdo.Id = ZNetView.m_initZDO.m_uid;
    UnityEngine.Object.Instantiate(prefab, ZNetView.m_initZDO.GetPosition(), ZNetView.m_initZDO.GetRotation());
  }
  // Redoing an object makes a new instance so have to keep track of the situation.
  private static readonly Dictionary<ZDOID, ZDOID> Regenerated = [];
  public static void Destroy(FakeZDO zdo)
  {
    while (Regenerated.ContainsKey(zdo.Id))
      zdo.Id = Regenerated[zdo.Id];
    zdo.Destroy();
  }

  public static string Print(IEnumerable<FakeZDO> zdos) => Print(zdos.Select(zdo => zdo.Prefab));
  public static string Print(IEnumerable<int> data)
  {
    if (data.Count() == 1) return DataHelper.Name(data.First());
    var names = data.GroupBy(DataHelper.Name);
    if (names.Count() == 1) return $"{names.First().Key} {names.First().Count()}x";
    return $" objects {data.Count()}x";
  }
}


public class EditData : UndoData
{
  public EditData(ZDO zdo) : base(new(zdo))
  {
    Original = zdo;
    Previous = Current;
  }
  public void Update()
  {
    Current = new(Original);
  }
  public override void Undo()
  {
    UndoHelper.Destroy(Current);
    UndoHelper.Place(Previous);
  }
  public override void Redo()
  {
    UndoHelper.Destroy(Previous);
    UndoHelper.Place(Current);
  }

  public FakeZDO Previous;
  public ZDO Original;
}

public class RemoveData(ZDO zdo) : UndoData(new(zdo))
{
  public override void Undo()
  {
    UndoHelper.Place(Current);
  }
  public override void Redo()
  {
    UndoHelper.Destroy(Current);
  }
}
public class SpawnData(ZDO zdo) : UndoData(new(zdo))
{
  public override void Undo()
  {
    UndoHelper.Destroy(Current);
  }
  public override void Redo()
  {
    UndoHelper.Place(Current);
  }
}

public abstract class UndoData(FakeZDO zdo)
{
  public FakeZDO Current = zdo;
  public abstract void Undo();
  public abstract void Redo();
}

public class UndoAction(IEnumerable<UndoData> data, IEnumerable<UndoTerrain>? terrainData = null) : MonoBehaviour, IUndoAction
{
  public readonly List<UndoData> Data = data.ToList();
  public readonly List<UndoTerrain> TerrainData = (terrainData ?? []).ToList();

  public void Append(IEnumerable<UndoData> data, IEnumerable<UndoTerrain> terrainData)
  {
    Data.AddRange(data);
    TerrainData.AddRange(terrainData);
  }

  private string CreateMessage()
  {
    var hasObjects = Data.Count > 0;
    var hasTerrain = TerrainData.Count > 0;
    if (hasObjects && hasTerrain) return $"Changed {UndoHelper.Print(Data.Select(data => data.Current))} + terrain";
    if (hasObjects) return $"Changed {UndoHelper.Print(Data.Select(data => data.Current))}";
    if (hasTerrain) return "Changed terrain";
    return "Changed";
  }

  public string Undo()
  {
    var message = CreateMessage();
    for (var i = TerrainData.Count - 1; i >= 0; i--)
      TerrainData[i].Undo();
    for (var i = Data.Count - 1; i >= 0; i--)
      Data[i].Undo();
    return message;
  }

  public string Redo()
  {
    var message = CreateMessage();
    foreach (var data in Data)
      data.Redo();
    foreach (var terrain in TerrainData)
      terrain.Redo();
    return message;
  }
}

///<summary>Catch new zdos for undo.</summary>
[HarmonyPatch(typeof(ZNetView), "Awake")]
public class AddedZDOs
{
  public static bool Track = false;
  public static void Postfix(ZNetView __instance)
  {
    if (Track) UndoHelper.AddSpawnAction(__instance.GetZDO());
  }
}
