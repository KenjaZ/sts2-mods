using System.Text.Json;
using MegaCrit.Sts2.Core.Modding;
using RelicTrade.Diagnostics;

namespace RelicTrade.Trade;

/// <summary>
/// Per-run trade count, stored through the game's ModStorage API (rule 6 of the workshop rules).
///
/// The count is written only when the game itself writes the run file, and read back when a run is
/// loaded, so a save/load rolls it back together with gold and relics.
/// </summary>
internal static class TradeRunStore
{
    private const string FileName = "run_trade_counts.json";
    private const int MaxEntries = 32;

    private sealed class CountEntry
    {
        public string Seed { get; set; } = "";
        public int Count { get; set; }
        public DateTimeOffset SavedAt { get; set; }
    }

    private static ModStorage? _storage;

    private static ModStorage? Storage
    {
        get
        {
            if (_storage != null) return _storage;
            try
            {
                _storage = ModStorage.For(Entry.ModId);
            }
            catch (Exception ex)
            {
                ErrorReport.Write("TradeRunStore.Storage", ex);
            }

            return _storage;
        }
    }

    internal static int? Load(string seed)
    {
        if (string.IsNullOrEmpty(seed)) return null;
        try
        {
            var text = Storage?.ReadText(FileName);
            if (string.IsNullOrEmpty(text)) return null;
            foreach (var entry in JsonSerializer.Deserialize<List<CountEntry>>(text) ?? new List<CountEntry>())
            {
                if (entry.Seed == seed) return entry.Count;
            }
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeRunStore.Load", ex);
        }

        return null;
    }

    internal static void Save(string seed, int count)
    {
        if (string.IsNullOrEmpty(seed)) return;
        try
        {
            var entries = ReadAll();
            entries.RemoveAll(entry => entry.Seed == seed);
            entries.Add(new CountEntry { Seed = seed, Count = count, SavedAt = DateTimeOffset.Now });
            if (entries.Count > MaxEntries)
            {
                entries = entries
                    .OrderByDescending(entry => entry.SavedAt)
                    .Take(MaxEntries)
                    .ToList();
            }

            WriteAll(entries);
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeRunStore.Save", ex);
        }
    }

    internal static void Clear(string seed)
    {
        if (string.IsNullOrEmpty(seed)) return;
        try
        {
            var entries = ReadAll();
            if (entries.RemoveAll(entry => entry.Seed == seed) > 0)
            {
                WriteAll(entries);
            }
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeRunStore.Clear", ex);
        }
    }

    private static List<CountEntry> ReadAll()
    {
        var text = Storage?.ReadText(FileName);
        if (string.IsNullOrWhiteSpace(text)) return new List<CountEntry>();
        return JsonSerializer.Deserialize<List<CountEntry>>(text) ?? new List<CountEntry>();
    }

    private static void WriteAll(List<CountEntry> entries)
    {
        var json = JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true });
        Storage?.WriteText(FileName, json);
    }
}
