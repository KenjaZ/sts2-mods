using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using RelicTrade.Trade;

namespace RelicTrade.Testing;

/// <summary>
/// TEST_BUILD only: one JSONL file per run/client, rest-site events only.
/// All public methods are [Conditional("TEST_BUILD")], so release builds contain no calls.
/// </summary>
internal static class RestSiteTestLog
{
    private static readonly object Gate = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };
    private static readonly ConditionalWeakTable<RestSiteSynchronizer, object> Attached = new();

    private static StreamWriter? _writer;
    private static bool _initializing;
    private static string _runId = "no-run";
    private static string _role = "unknown";
    private static ulong _netId;

    [Conditional("TEST_BUILD")]
    public static void Event(string name, object? data = null)
    {
#if TEST_BUILD
        EnsureInitialized();
        WriteRecord(name, data);
#endif
    }

    [Conditional("TEST_BUILD")]
    public static void OnRestSiteBegin(RestSiteSynchronizer synchronizer)
    {
#if TEST_BUILD
        EnsureInitialized();
        try
        {
            if (Attached.TryGetValue(synchronizer, out _)) return;
            Attached.Add(synchronizer, new object());

            synchronizer.BeforePlayerOptionChosen += (option, playerId) =>
                Event("rest_site_choose_before", new
                {
                    player = playerId,
                    option = option.OptionId
                });

            synchronizer.AfterPlayerOptionChosen += (option, success, playerId) =>
                Event("rest_site_choose_after", new
                {
                    player = playerId,
                    option = option.OptionId,
                    success
                });

            var runState = RunManager.Instance?.DebugOnlyGetState();
            if (runState == null) return;

            foreach (var player in runState.Players)
            {
                var options = synchronizer.GetOptionsForPlayer(player)
                    .Select(option => new { id = option.OptionId, enabled = option.IsEnabled })
                    .ToArray();

                Event("rest_site_begin", new
                {
                    player = player.NetId,
                    act = runState.CurrentActIndex,
                    floor = runState.TotalFloor,
                    options
                });
            }
        }
        catch
        {
            // Never let test logging affect gameplay.
        }
#endif
    }

    private static void EnsureInitialized()
    {
#if TEST_BUILD
        if (_writer != null || _initializing) return;
        _initializing = true;
        try
        {
            _runId = $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..23];
            _role = RunManager.Instance?.NetService?.Type.ToString() ?? "unknown";
            _netId = RunManager.Instance?.NetService?.NetId ?? 0;

            var exe = OS.GetExecutablePath();
            var gameRoot = Path.GetDirectoryName(exe) ?? Directory.GetCurrentDirectory();
            var dir = Path.Combine(gameRoot, "RelicTradeTest");
            Directory.CreateDirectory(dir);

            var safeRole = string.Concat(_role.Where(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_'));
            var suffix = Guid.NewGuid().ToString("N")[..6];
            var file = Path.Combine(dir,
                $"run_{DateTime.Now:yyyyMMdd_HHmmss}_{safeRole}_{_netId}_{System.Environment.ProcessId}_{suffix}.log");

            _writer = new StreamWriter(file, append: false, Encoding.UTF8) { AutoFlush = true };
            WriteRecord("log_start", new { file, gameRoot, role = _role, netId = _netId });
        }
        catch
        {
            _writer = null;
        }
        finally
        {
            _initializing = false;
        }
#endif
    }

    private static void WriteRecord(string name, object? data)
    {
#if TEST_BUILD
        if (_writer == null) return;
        try
        {
            // identity is captured at file creation, which can happen before the run/network
            // exists (mod init); refresh so every line names the real peer.
            RefreshIdentity();
            var snapshot = TradeSnapshot();

            var line = JsonSerializer.Serialize(new
            {
                runId = _runId,
                time = DateTimeOffset.Now.ToString("O"),
                pid = System.Environment.ProcessId,
                role = _role,
                netId = _netId,
                // Progression after the last completed trade: the price the NEXT trade costs.
                tradeCount = snapshot.Count,
                nextPrice = snapshot.Price,
                nextShare = snapshot.Share,
                evt = name,
                data
            }, JsonOptions);

            lock (Gate)
            {
                _writer.WriteLine(line);
            }
        }
        catch
        {
            // Never let test logging affect gameplay.
        }
#endif
    }

    private static void RefreshIdentity()
    {
#if TEST_BUILD
        try
        {
            var net = RunManager.Instance?.NetService;
            if (net == null) return;
            _role = net.Type.ToString();
            _netId = net.NetId;
        }
        catch
        {
            // keep the previous identity
        }
#endif
    }

    private static (int Count, int Price, int Share) TradeSnapshot()
    {
#if TEST_BUILD
        try
        {
            return (TradeManager.TradeCountForLog, TradeManager.CurrentPrice, TradeManager.CurrentShare);
        }
        catch
        {
            // Config may not be ready during early mod init; never drop the record for it.
            return (0, 0, 0);
        }
#else
        return (0, 0, 0);
#endif
    }
}
