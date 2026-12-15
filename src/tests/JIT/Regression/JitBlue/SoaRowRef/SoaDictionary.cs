// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

internal static class SoaDictionary
{
    private const string SwitchName = "System.Collections.ExperimentalDictionaryValueColumn";

    public static void Main()
    {
        foreach (bool enabled in new[] { false, true })
        {
            AppContext.SetSwitch(SwitchName, enabled);
            CheckValues<int>(i => i, enabled);
            CheckValues<uint>(i => (uint)i, enabled);
            CheckValues<long>(i => i, enabled);
            CheckValues<ulong>(i => (ulong)i, enabled);
            CheckValues<float>(i => i, enabled);
            CheckValues<double>(i => i, enabled);
            CheckFloatingPoint(enabled);
            CheckAlternateKeys();
            CheckCrossLayoutCopy(enabled);
        }

        AppContext.SetSwitch(SwitchName, true);
        var ordinary = new Dictionary<int, string> { [0] = "text" };
        Check(!HasValueColumn(ordinary), "reference TValue uses the ordinary entries");
        Check(ordinary.ContainsValue("text"), "ordinary ContainsValue");
        Console.WriteLine("Dictionary column correctness passed.");
    }

    private static void CheckValues<T>(Func<int, T> convert, bool enabled)
    {
        // Cross the 32-entry bitmap boundary and leave a vector tail.
        const int count = 133;
        var map = new Dictionary<int, T>(count);
        for (int i = 0; i < count; i++)
        {
            map.Add(i, convert(i));
        }

        Check(HasValueColumn(map) == enabled, "requested storage layout");
        for (int i = 0; i < count; i += 2)
        {
            Check(map.Remove(i, out T removed) && Equals(removed, convert(i)), "remove with value");
            Check(!map.ContainsValue(convert(i)), "deleted lane rejected");
            Check(map.ContainsValue(convert(i % (count - 1) + 1)), "live lane found");
        }

        ref T existing = ref CollectionsMarshal.GetValueRefOrNullRef(map, 1);
        existing = convert(10_000);
        Check(map.ContainsValue(convert(10_000)) && !map.ContainsValue(convert(1)), "ref mutation visible to SIMD");
        ref T inserted = ref CollectionsMarshal.GetValueRefOrAddDefault(map, -1, out bool existed);
        Check(!existed && Equals(inserted, default(T)), "ref insertion resets reused slot");
        inserted = convert(10_001);
        Check(map.ContainsValue(convert(10_001)), "new ref mutation visible");
        Check(Unsafe.IsNullRef(ref CollectionsMarshal.GetValueRefOrNullRef(map, 2)), "removed key has null ref");

        map.EnsureCapacity(1000);
        Check(map.ContainsValue(convert(10_000)) && !map.ContainsValue(convert(0)), "resize preserves live bits");
        map.TrimExcess();
        Check(map.ContainsValue(convert(10_001)) && !map.ContainsValue(convert(2)), "trim repacks live bits");

        var copy = new Dictionary<int, T>(map);
        var values = new T[copy.Count];
        copy.Values.CopyTo(values, 0);
        var boxed = new DictionaryEntry[copy.Count];
        ((ICollection)copy).CopyTo(boxed, 0);
        int position = 0;
        foreach (KeyValuePair<int, T> pair in copy)
        {
            Check(Equals(pair.Value, map[pair.Key]), "copy constructor and enumeration");
            Check(Equals(pair.Value, values[position]) && Equals(pair.Value, boxed[position].Value), "CopyTo");
            position++;
        }
        Check(position == copy.Count, "enumerated all live entries");

        map.Clear();
        map[0] = convert(9);
        Check(map.ContainsValue(convert(9)) && !map.ContainsValue(convert(10_000)), "clear and reuse");
    }

    private static void CheckFloatingPoint(bool enabled)
    {
        var single = new Dictionary<int, float>();
        var dbl = new Dictionary<int, double>();
        for (int i = 0; i < 64; i++)
        {
            single.Add(i, i + 1);
            dbl.Add(i, i + 1);
        }

        Check(HasValueColumn(single) == enabled && HasValueColumn(dbl) == enabled, "floating layout");
        single[0] = BitConverter.Int32BitsToSingle(unchecked((int)0x7FC0_0001));
        dbl[0] = BitConverter.Int64BitsToDouble(unchecked((long)0x7FF8_0000_0000_0001));
        single[1] = -0.0f;
        dbl[1] = -0.0;
        Check(single.ContainsValue(float.NaN) && dbl.ContainsValue(double.NaN), "NaN payload equality");
        Check(single.ContainsValue(0.0f) && dbl.ContainsValue(0.0), "signed zero equality");
        single.Remove(0);
        dbl.Remove(0);
        Check(!single.ContainsValue(float.NaN) && !dbl.ContainsValue(double.NaN), "removed NaN");
    }

    private static void CheckAlternateKeys()
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal) { ["seed"] = 7 };
        var lookup = map.GetAlternateLookup<ReadOnlySpan<char>>();
        ref int existing = ref CollectionsMarshal.GetValueRefOrNullRef(lookup, "seed".AsSpan());
        existing = 11;
        ref int added = ref CollectionsMarshal.GetValueRefOrAddDefault(lookup, "second".AsSpan(), out bool existed);
        Check(!existed && added == 0, "alternate ref insertion");
        added = 12;
        Check(map.ContainsValue(11) && map.ContainsValue(12), "alternate ref sets column");
        Check(lookup.Remove("seed".AsSpan(), out string key, out int removed) && key == "seed" && removed == 11,
            "alternate remove returns the value");
        Check(!map.ContainsValue(11), "alternate remove clears the live bit");
    }

    private static void CheckCrossLayoutCopy(bool sourceEnabled)
    {
        var source = new Dictionary<int, int> { [1] = 17, [2] = 18 };
        source.Remove(1);
        AppContext.SetSwitch(SwitchName, !sourceEnabled);
        var copy = new Dictionary<int, int>(source);
        Check(HasValueColumn(copy) != HasValueColumn(source), "copy across layouts");
        Check(copy.Count == 1 && copy[2] == 18 && !copy.ContainsValue(17), "cross-layout live value");
    }

    private static bool HasValueColumn<TKey, TValue>(Dictionary<TKey, TValue> map) where TKey : notnull =>
        typeof(Dictionary<TKey, TValue>).GetField("_valueColumn", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(map) is not null;

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
