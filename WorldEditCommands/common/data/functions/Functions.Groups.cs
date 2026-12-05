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
    var sub = value.Substring(1, value.Length - 2);
    if (!TryGetValuesFromGroup(sub, out var valuesFromGroup)) return null;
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

  private static bool TryGetValuesFromGroup(string group, out List<string> values)
  {
    values = [];
    HashSet<int> handled = [];
    AddGroupValues(group, values, handled);
    return values.Count > 0;
  }

  private static bool AddGroupValues(string group, List<string> values, HashSet<int> handled)
  {
    var hash = ValueGroups.Hash(group);
    if (!ValueGroups.TryGet(hash, out var groupValues)) return false;
    if (!handled.Add(hash)) return true;
    foreach (var groupValue in groupValues)
    {
      if (groupValue.StartsWith("<", StringComparison.OrdinalIgnoreCase) && groupValue.EndsWith(">", StringComparison.OrdinalIgnoreCase))
      {
        var subGroup = groupValue.Substring(1, groupValue.Length - 2);
        if (AddGroupValues(subGroup, values, handled))
          continue;
      }
      values.Add(groupValue);
    }
    return true;
  }
}
