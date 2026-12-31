using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Store scene names, never build indices. Reordering the build list must not change a saved run.
[Serializable]
public sealed class RoguelikeRoute
{
    public List<string> order = new List<string>();
    public int cleared;
    public bool Finished => order.Count > 0 && cleared == order.Count;
    public string Next => cleared < order.Count ? order[cleared] : null;

    static readonly Regex Pattern = new Regex(@"^Map_([0-9]+)(?:[ _-].*)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static int Number(string scene)
    {
        var match = Pattern.Match(scene ?? "");
        return match.Success && int.TryParse(match.Groups[1].Value, out int n) ? n : 0;
    }

    public static string Label(string scene)
    {
        string label = Regex.Replace(scene, @"^\w{3}_\d+", "").Trim(' ', '_', '-').Replace('_', ' ');
        return string.IsNullOrEmpty(label) ? "Map " + Number(scene) : label;
    }

    public void Sync(IEnumerable<string> scenes, Random random)
    {
        var available = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in scenes)
            if (Number(name) > 0) available.Add(name);

        var kept = new List<string>();
        int completed = 0;
        if (order != null)
            for (int i = 0; i < order.Count; i++)
                if (available.Remove(order[i]))
                {
                    kept.Add(order[i]);
                    if (i < cleared) completed++;
                }

        // New maps join the remaining pool. Preserve the next checkpoint and completed prefix.
        int start = kept.Count;
        kept.AddRange(available);
        order = kept;
        cleared = completed;
        Shuffle(start, random);
    }

    void Shuffle(int start, Random random)
    {
        for (int i = order.Count - 1; i > start; i--)
        {
            int j = random.Next(start, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
    }

    public void Restart(Random random)
    {
        cleared = 0;
        Shuffle(0, random);
    }

    public bool Complete(string scene)
    {
        // Also support entering a map directly from the Unity editor or demo portal.
        int index = order.IndexOf(scene, cleared);
        if (index < 0) return false;
        (order[cleared], order[index]) = (order[index], order[cleared]);
        cleared++;
        return true;
    }
}
