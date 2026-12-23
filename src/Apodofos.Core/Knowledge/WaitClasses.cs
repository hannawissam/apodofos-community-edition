// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

namespace Apodofos.Core.Knowledge;

/// <summary>The wait class of every wait event of Oracle Database 19c. Statspack prints no class, and it cuts long event names off.</summary>
public static class WaitClasses
{
    /// <summary>Statspack prints at least this many characters of a name before it cuts it off.</summary>
    private const int ShortestCut = 20;

    private static readonly Lazy<SortedDictionary<string, string>> Events = new(Load);

    private static SortedDictionary<string, string> Load()
    {
        var events = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var stream = typeof(WaitClasses).Assembly.GetManifestResourceStream("Apodofos.WaitClasses.txt");
        if (stream is null) return events;
        using var reader = new StreamReader(stream);
        var current = "";
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == '#') continue;
            if (line[0] == '[' && line[^1] == ']') current = line[1..^1];
            else events.TryAdd(line, current);
        }
        return events;
    }

    /// <summary>The full name of an event that the report cut off; the name itself when it is complete, unknown or fits several events.</summary>
    public static string FullName(string name)
    {
        var n = name.Trim();
        if (n.Length < ShortestCut || Events.Value.ContainsKey(n)) return n;
        var fits = Events.Value.Keys.Where(k => k.StartsWith(n, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
        return fits.Count == 1 ? fits[0] : n;
    }

    /// <summary>The class of an event, also of one that was cut off when every event that fits has the same class; null when it is not known.</summary>
    public static string? Of(string name)
    {
        var n = name.Trim();
        if (Events.Value.TryGetValue(n, out var exact)) return exact;
        if (n.Length < ShortestCut) return null;
        var classes = Events.Value.Where(e => e.Key.StartsWith(n, StringComparison.OrdinalIgnoreCase)).Select(e => e.Value).Distinct(StringComparer.Ordinal).Take(2).ToList();
        return classes.Count == 1 ? classes[0] : null;
    }
}
