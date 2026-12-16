using System;
using System.Collections.Generic;
using System.Linq;
using ServerDevcommands;
using UnityEngine;
namespace Data;

public class DataHelper
{
  public static string Name(int hash) => Utils.GetPrefabName(ZNetScene.instance.GetPrefab(hash));
  public static ZDO Regen(ZDO existing, ZDO zdo)
  {
    ZNetScene.instance.CreateObject(zdo);
    Destroy(existing);
    return zdo;
  }
  public static ZDO Regen(ZDO existing, PlainDataEntry data)
  {
    var newZdo = CloneBase(existing);
    data.Write(newZdo);
    ZNetScene.instance.CreateObject(newZdo);
    Destroy(existing);
    return newZdo;
  }
  public static void Destroy(ZDO zdo)
  {
    zdo.SetOwner(ZDOMan.instance.m_sessionID);
    if (ZNetScene.instance.m_instances.TryGetValue(zdo, out var view) && view)
      ZNetScene.instance.Destroy(view.gameObject);
    else
      ZDOMan.instance.DestroyZDO(zdo);

  }
  public static ZDO CloneBase(ZDO zdo)
  {
    var clone = ZDOMan.instance.CreateNewZDO(zdo.m_position, zdo.m_prefab);
    clone.m_prefab = zdo.m_prefab;
    clone.m_rotation = zdo.m_rotation;
    clone.Type = zdo.Type;
    clone.Distant = zdo.Distant;
    clone.Persistent = zdo.Persistent;
    // Needed to trigger changes.
    clone.IncreaseDataRevision();
    return clone;
  }
  public static ZDO CloneWithKeys(ZDO zdo, string[] keys)
  {
    var fields = keys.Where(key => key.Contains('.')).SelectMany(key => new[] { "HasFields", "HasFields" + key.Split('.')[0] });
    var hashed = keys.Concat(fields).Select(ZdoHelper.Hash).ToHashSet();
    var clone = CloneBase(zdo);
    var id = zdo.m_uid;
    var cid = clone.m_uid;
    foreach (var key in hashed)
    {
      if (ZDOExtraData.GetFloat(id, key, out var value))
        ZDOExtraData.Set(cid, key, value);
      if (ZDOExtraData.GetVec3(id, key, out var vec))
        ZDOExtraData.Set(cid, key, vec);
      if (ZDOExtraData.GetQuaternion(id, key, out var quat))
        ZDOExtraData.Set(cid, key, quat);
      if (ZDOExtraData.GetInt(id, key, out var i))
        ZDOExtraData.Set(cid, key, i);
      if (ZDOExtraData.GetLong(id, key, out var l))
        ZDOExtraData.Set(cid, key, l);
      if (ZDOExtraData.GetString(id, key, out var s))
        ZDOExtraData.Set(cid, key, s);
      if (ZDOExtraData.GetByteArray(id, key, out var b))
        ZDOExtraData.Set(cid, key, b);
    }
    return clone;
  }

  private static IEnumerable<KeyValuePair<int, T>> GetValues<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> values, ZDOID id) =>
    values.TryGetValue(id, out var data) ? data : Enumerable.Empty<KeyValuePair<int, T>>();

  public static IEnumerable<int> GetKeys(ZDO zdo)
  {
    var id = zdo.m_uid;
    var floats = GetValues(ZDOExtraData.s_floats, id).Select(kvp => kvp.Key);
    var vecs = GetValues(ZDOExtraData.s_vec3, id).Select(kvp => kvp.Key);
    var quats = GetValues(ZDOExtraData.s_quats, id).Select(kvp => kvp.Key);
    var ints = GetValues(ZDOExtraData.s_ints, id).Select(kvp => kvp.Key);
    var longs = GetValues(ZDOExtraData.s_longs, id).Select(kvp => kvp.Key);
    var strings = GetValues(ZDOExtraData.s_strings, id).Select(kvp => kvp.Key);
    var byteArrays = GetValues(ZDOExtraData.s_byteArrays, id).Select(kvp => kvp.Key);
    return floats.Concat(vecs).Concat(quats).Concat(ints).Concat(longs).Concat(strings).Concat(byteArrays);
  }
  public static bool HasKey(ZDO zdo, string[] keys)
  {
    var hashed = keys.Select(ZdoHelper.Hash).ToHashSet();
    return GetKeys(zdo).Any(hashed.Contains);
  }
  public static ZDO CloneWithoutKeys(ZDO zdo, string[] keys)
  {
    var hashed = keys.Select(ZdoHelper.Hash).ToHashSet();
    var clone = CloneBase(zdo);
    var id = zdo.m_uid;
    var cid = clone.m_uid;
    var floats = GetValues(ZDOExtraData.s_floats, id).Where(kvp => !hashed.Contains(kvp.Key)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    var vecs = GetValues(ZDOExtraData.s_vec3, id).Where(kvp => !hashed.Contains(kvp.Key)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    var quats = GetValues(ZDOExtraData.s_quats, id).Where(kvp => !hashed.Contains(kvp.Key)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    var ints = GetValues(ZDOExtraData.s_ints, id).Where(kvp => !hashed.Contains(kvp.Key)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    var longs = GetValues(ZDOExtraData.s_longs, id).Where(kvp => !hashed.Contains(kvp.Key)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    var strings = GetValues(ZDOExtraData.s_strings, id).Where(kvp => !hashed.Contains(kvp.Key)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    var byteArrays = GetValues(ZDOExtraData.s_byteArrays, id).Where(kvp => !hashed.Contains(kvp.Key)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

    foreach (var kvp in floats)
      ZDOExtraData.Set(cid, kvp.Key, kvp.Value);
    foreach (var kvp in vecs)
      ZDOExtraData.Set(cid, kvp.Key, kvp.Value);
    foreach (var kvp in quats)
      ZDOExtraData.Set(cid, kvp.Key, kvp.Value);
    foreach (var kvp in ints)
      ZDOExtraData.Set(cid, kvp.Key, kvp.Value);
    foreach (var kvp in longs)
      ZDOExtraData.Set(cid, kvp.Key, kvp.Value);
    foreach (var kvp in strings)
      ZDOExtraData.Set(cid, kvp.Key, kvp.Value);
    foreach (var kvp in byteArrays)
      ZDOExtraData.Set(cid, kvp.Key, kvp.Value);
    return clone;
  }
  public static List<string> Print(ZDO zdo)
  {
    var prefab = ZNetScene.instance.GetPrefab(zdo.m_prefab);
    var id = zdo.m_uid;
    List<string> lines = [
      $"Id: {id}",
      $"Prefab: {(prefab ? prefab.name : "Unknown")}",
      $"Owner: {zdo.GetOwner()}",
      $"Position: {Helper.PrintVectorXZY(zdo.m_position)} (vec x,z,y)",
      $"Rotation: {Helper.PrintVectorYXZ(zdo.m_rotation)} (quat y,x,z)",
      $"Revision: {zdo.DataRevision} + {zdo.OwnerRevision}"
    ];
    var vecs = GetValues(ZDOExtraData.s_vec3, id).Select(kvp => $"{ZdoHelper.ReverseHash(kvp.Key)}: {Helper.PrintVectorXZY(kvp.Value)} (vec x,z,y)");
    var ints = GetValues(ZDOExtraData.s_ints, id).Select(kvp => $"{ZdoHelper.ReverseHash(kvp.Key)}: {kvp.Value} (int)");
    var floats = GetValues(ZDOExtraData.s_floats, id).Select(kvp => $"{ZdoHelper.ReverseHash(kvp.Key)}: {kvp.Value} (float)");
    var quats = GetValues(ZDOExtraData.s_quats, id).Select(kvp => $"{ZdoHelper.ReverseHash(kvp.Key)}: {Helper.PrintAngleYXZ(kvp.Value)} (quat y,x,z)");
    var strings = GetValues(ZDOExtraData.s_strings, id).Select(kvp => $"{ZdoHelper.ReverseHash(kvp.Key)}: {kvp.Value} (string)");
    var longs = GetValues(ZDOExtraData.s_longs, id).Select(kvp => $"{ZdoHelper.ReverseHash(kvp.Key)}: {kvp.Value} (long)");
    var byteArrays = GetValues(ZDOExtraData.s_byteArrays, id).Select(kvp => $"{ZdoHelper.ReverseHash(kvp.Key)}: {Convert.ToBase64String(kvp.Value)} (byte array)");
    return [.. lines, .. vecs, .. ints, .. floats, .. quats, .. strings, .. longs, .. byteArrays];
  }
  // Deprecated: Can remove later.
  public static ZDO? Init(int prefab, Transform tr, DataEntry? data) => Init(prefab, tr.position, tr.rotation, tr.localScale, data);
  public static ZDO? Init(int prefab, Vector3 pos, Quaternion rot, Vector3? scale, DataEntry? data)
  {
    CleanUp();
    var obj = ZNetScene.instance.GetPrefab(prefab);
    if (!obj) return null;
    return Init(obj, pos, rot, scale, data, []);
  }
  public static ZDO? Init(GameObject obj, Vector3 pos, Quaternion rot, Vector3? scale, DataEntry? data, Dictionary<string, string> pars) =>
    Init(obj, pos, rot, scale, data, pars, false);

  internal static ZDO? Init(GameObject obj, Vector3 pos, Quaternion rot, Vector3? scale, DataEntry? data, Dictionary<string, string> pars, bool force)
  {
    CleanUp();
    if (data == null && scale == null && !force) return null;
    if (!obj.TryGetComponent<ZNetView>(out var view)) return null;
    var prefab = Utils.GetPrefabName(obj).GetStableHashCode();
    ZNetView.m_initZDO = ZDOMan.instance.CreateNewZDO(pos, prefab);
    ZNetView.m_initZDO.Type = view.m_type;
    ZNetView.m_initZDO.Distant = view.m_distant;
    ZNetView.m_initZDO.Persistent = view.m_persistent;
    ZNetView.m_initZDO.m_prefab = prefab;
    // Data values override the prefab defaults.
    if (data != null)
      Write(data, pars, ZNetView.m_initZDO);
    ZNetView.m_initZDO.m_rotation = rot.eulerAngles;
    if (!view.m_syncInitialScale && scale != null && WorldEditCommands.WorldEditCommands.IsTweaks)
    {
      ZNetView.m_initZDO.Set(Hash.HasFields, true);
      ZNetView.m_initZDO.Set("HasFieldsZNetView", true);
      ZNetView.m_initZDO.Set("ZNetView.m_syncInitialScale", true);
      view.m_syncInitialScale = true;
      Console.instance.AddString("Note: Scaling set to true.");
    }
    if (view.m_syncInitialScale && scale != null)
      ZNetView.m_initZDO.Set(ZDOVars.s_scaleHash, scale.Value);
    ZNetView.m_initZDO.DataRevision = 0;
    // This is needed to trigger the ZDO sync.
    ZNetView.m_initZDO.IncreaseDataRevision();
    return ZNetView.m_initZDO;
  }
  public static void CleanUp()
  {
    ZNetView.m_initZDO = null;
  }


  public static DataEntry? Merge(params DataEntry?[] datas)
  {
    var nonNull = datas.Where(d => d != null).ToArray();
    if (nonNull.Length == 0) return null;
    if (nonNull.Length == 1) return nonNull[0];
    DataEntry result = new();
    foreach (var data in nonNull)
      result.Load(data!);
    return result;
  }

  public static DataEntry Get(string name)
  {
    var hash = name.GetStableHashCode();
    if (!DataLoading.Data.TryGetValue(hash, out var data))
    {
      try
      {
        return DataLoading.Data[hash] = new DataEntry(new ZPackage(name));
      }
      catch (Exception e)
      {
        if (name.Contains("=") || name.Length > 32)
          throw new InvalidOperationException($"Can't load data value: {name}", e);
        else
          throw new InvalidOperationException($"Can't find data entry: {name}", e);
      }
    }
    return data;
  }
  // Evaluates parameters, values and legacy formats into plain data.
  public static PlainDataEntry Resolve(DataEntry data, Dictionary<string, string> pars, ZDO? zdo)
  {
    PlainDataEntry resolved = new();
    resolved.Load(data, new ParFunctions(pars, zdo), zdo);
    return resolved;
  }
  public static void Write(DataEntry data, Dictionary<string, string> pars, ZDO zdo) => Resolve(data, pars, zdo).Write(zdo);
  public static string Base64(Dictionary<string, string> pars, string data)
  {
    if (!DataLoading.Data.TryGetValue(data.GetStableHashCode(), out var zdo))
      return data;
    return Resolve(zdo, pars, null).GetBase64();
  }

}