// Shared code: keep identical in EWD, EWP and WEC (common/). Sync changes to all three.
using System;
using System.Collections.Generic;

namespace Data;

public partial class Functions
{
  // Function value could be a value group, so that has to be resolved.
  private static string ResolveValue(string value)
  {
    if (!value.StartsWith("<", StringComparison.OrdinalIgnoreCase)) return value;
    if (!value.EndsWith(">", StringComparison.OrdinalIgnoreCase)) return value;
    var sub = value.Substring(1, value.Length - 2);
    if (TryGetValueFromGroup(sub, out var valueFromGroup))
      return valueFromGroup;
    return value;
  }

  // shortcut: Limit each group expression to 256 lookups; revisit for larger generated expressions.
  private const int ConditionGroupBudget = 256;

  // Condition values can reference value groups, so these are expanded to all values.
  private string? ResolveConditionValue(string value, ref int budget)
  {
    var hash = ValueGroups.Hash(value.Substring(1, value.Length - 2));
    if (!ValueGroups.TryGet(hash, out var members) || members.Count == 0) return null;
    if (members.Count == 1 && members[0].IndexOf('<') < 0) return members[0];

    List<string> valuesFromGroup = [];
    AddGroupValues(members, valuesFromGroup, [hash]);
    if (valuesFromGroup.Count == 0) return null;
    List<string> resolved = [];
    foreach (var groupValue in valuesFromGroup)
    {
      var result = Replace(groupValue, false, true, ref budget, true);
      if (result != null)
        resolved.Add(result);
    }
    return resolved.Count > 0 ? string.Join(",", resolved) : null;
  }

  private static bool TryGetValueFromGroup(string group, out string value)
  {
    if (!ValueGroups.TryGetRandom(group, out value)) return false;
    // Value from group could be another group, so yet another resolve is needed.
    value = ResolveValue(value);
    return true;
  }

  private static void AddGroupValues(List<string> groupValues, List<string> values, HashSet<int> handled)
  {
    foreach (var groupValue in groupValues)
    {
      if (groupValue.StartsWith("<", StringComparison.OrdinalIgnoreCase) && groupValue.EndsWith(">", StringComparison.OrdinalIgnoreCase))
      {
        var hash = ValueGroups.Hash(groupValue.Substring(1, groupValue.Length - 2));
        if (ValueGroups.TryGet(hash, out var subGroup))
        {
          if (handled.Add(hash)) AddGroupValues(subGroup, values, handled);
          continue;
        }
      }
      values.Add(groupValue);
    }
  }
}
