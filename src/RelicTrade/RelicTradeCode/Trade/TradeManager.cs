using System.Reflection;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using RelicTrade.Diagnostics;
using RelicTrade.Testing;
using RelicTrade.UI;
using STS2RitsuLib.Networking.Sidecar;

namespace RelicTrade.Trade;

internal enum TradePhase
{
    Inviting,
    Selecting,
    Committing,
    Committed,
    Aborted
}

internal sealed class LocalTradeSession
{
    public required string TradeId;
    public required ulong A;
    public required ulong B;
    public required bool IsInitiator;
    public required int Price;
    public required int Share;
    public TaskCompletionSource<bool> Completion { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int? MyIndex;
    public string? MyRelicId;
    public int? OtherIndex;
    public string? OtherRelicId;
    public bool MyConfirmed;
    public bool OtherConfirmed;
    public bool Started;
    public bool TimeoutStarted;
}

internal sealed class HostTradeSession
{
    public required string TradeId;
    public required ulong A;
    public required ulong B;
    public required int Price;
    public required int Share;
    public TradePhase Phase = TradePhase.Inviting;

    public int? IndexA;
    public int? IndexB;
    public string? RelicIdA;
    public string? RelicIdB;
    public bool ConfirmedA;
    public bool ConfirmedB;
    public bool Committing;
}

internal static class TradeManager
{
    private const string ModuleId = "RelicTrade";

    private static readonly RitsuLibSidecarSyncMessageDescriptor<TradeNetMessage> Descriptor = new(
        ModuleId: ModuleId,
        MessageKey: "trade_message",
        Serialize: static message => JsonSerializer.SerializeToUtf8Bytes(message),
        Deserialize: static bytes => JsonSerializer.Deserialize<TradeNetMessage>(bytes)!,
        Handle: HandleWireAsync,
        ShouldBuffer: true,
        FailurePolicy: RitsuLibSidecarSyncFailurePolicy.BestEffort,
        DispatchLocalOnBroadcast: false,
        ShouldBroadcast: false);

    private static bool _registered;
    private static RunState? _runState;
    private static RunLobby? _hookedLobby;
    private static int _tradeCount;

    private static LocalTradeSession? _local;
    private static readonly Dictionary<string, HostTradeSession> HostSessions = new();
    private static readonly Dictionary<ulong, string> PlayerLocks = new();
    private static readonly SemaphoreSlim CommitGate = new(1, 1);
    private static readonly Dictionary<ulong, TaskCompletionSource<bool>> RemoteWaiters = new();
    private static readonly MethodInfo? UpdateRestSiteOptionsMethod = typeof(NRestSiteRoom)
        .GetMethod("UpdateRestSiteOptions", BindingFlags.Instance | BindingFlags.NonPublic);

    internal static TradeConfig Config => TradeSettings.Current;

    internal static int CurrentPrice => Config.ComputePrice(_tradeCount);

    internal static int TradeCountForLog => _tradeCount;

    public static int CurrentShare => Config.ShareOf(CurrentPrice);

    /// <summary>
    /// The commit broadcast reaches every peer, so each one can adopt the host's trade count.
    /// Adopting it keeps the top-bar price and any open trade window in step with the host.
    /// </summary>
    internal static void SyncTradeCount(int tradeCount)
    {
        if (tradeCount <= _tradeCount) return;
        _tradeCount = tradeCount;
    }

    /// <summary>Authoritative count from the host (used after a save is loaded).</summary>
    private static void ApplyHostTradeCount(int tradeCount)
    {
        var previous = _tradeCount;
        _tradeCount = Math.Max(0, tradeCount);
        RestSiteTestLog.Event("trade_count_sync", new { previous, tradeCount = _tradeCount });
    }

    /// <summary>The game is about to write a run save: persist the count with it.</summary>
    internal static void OnRunSaved()
    {
        try
        {
            var state = RunManager.Instance?.DebugOnlyGetState();
            if (state == null) return;
            var seed = state.Rng.StringSeed;
            TradeRunStore.Save(seed, _tradeCount);
            RestSiteTestLog.Event("trade_run_save", new { seed, tradeCount = _tradeCount });
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.OnRunSaved", ex);
        }
    }

    /// <summary>A brand-new run started: its seed must not inherit an older run's count.</summary>
    internal static void OnNewRun(RunState state)
    {
        try
        {
            if (state == null) return;
            var seed = state.Rng.StringSeed;
            TradeRunStore.Clear(seed);
            RestSiteTestLog.Event("trade_run_new", new { seed });
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.OnNewRun", ex);
        }
    }

    private static void BroadcastTradeCount()
    {
        if (!IsHost) return;
        try
        {
            var state = RunManager.Instance?.DebugOnlyGetState();
            if (state == null || state.Players.Count < 2) return;
            RitsuLibSidecarSyncMessages.Broadcast(RunManager.Instance?.NetService, Descriptor,
                new TradeNetMessage
                {
                    Kind = "count",
                    From = LocalNetId,
                    TradeCount = _tradeCount,
                    Price = CurrentPrice
                });
            RestSiteTestLog.Event("trade_count_broadcast", new { tradeCount = _tradeCount });
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.BroadcastTradeCount", ex);
        }
    }

    /// <summary>
    /// One-line JSON snapshot for TestPilot (`query states` / the registered "RelicTrade" state).
    /// Read-only: it never mutates the session. Kept out of the hot path; tests poll it.
    /// </summary>
    internal static string DescribeStateForTest()
    {
        EnsureRunState();
        var runState = RunManager.Instance?.DebugOnlyGetState();
        var local = _local;

        object?[] players = runState == null
            ? Array.Empty<object?>()
            : runState.Players.Select(player => (object?)new
            {
                netId = player.NetId,
                gold = player.Gold,
                relics = player.Relics.Select(relic => relic.Id.Entry).ToArray()
            }).ToArray();

        var hostSessions = HostSessions.Values.Select(host => new
        {
            trade = host.TradeId,
            a = host.A,
            b = host.B,
            phase = host.Phase.ToString(),
            price = host.Price,
            share = host.Share,
            indexA = host.IndexA,
            indexB = host.IndexB,
            confirmedA = host.ConfirmedA,
            confirmedB = host.ConfirmedB
        }).ToArray();

        var locks = PlayerLocks
            .Select(lockEntry => new { player = lockEntry.Key, trade = lockEntry.Value })
            .ToArray();

        var snapshot = new
        {
            inRun = RunManager.Instance?.IsInProgress ?? false,
            localNetId = LocalNetId,
            tradeCount = _tradeCount,
            price = CurrentPrice,
            share = CurrentShare,
            players,
            hostSessions,
            locks,
            local = local == null ? null : (object)new
            {
                trade = local.TradeId,
                a = local.A,
                b = local.B,
                initiator = local.IsInitiator,
                started = local.Started,
                price = local.Price,
                share = local.Share,
                myIndex = local.MyIndex,
                myRelic = local.MyRelicId,
                otherIndex = local.OtherIndex,
                otherRelic = local.OtherRelicId,
                myConfirmed = local.MyConfirmed,
                otherConfirmed = local.OtherConfirmed
            }
        };

        return JsonSerializer.Serialize(snapshot);
    }

    public static bool CanAfford(Player player) => player.Gold >= CurrentShare;

    public static bool IsBusy(Player player) => PlayerLocks.ContainsKey(player.NetId);

    public static LocalTradeSession? Local => _local;

    public static void Initialize()
    {
        if (_registered) return;
        try
        {
            RitsuLibSidecarSyncMessages.Register(Descriptor);
            _registered = true;
            Entry.Logger.Info("TradeManager network descriptor registered.");

            // TEST_BUILD: expose the state snapshot to TestPilot when its bridge is present.
            UiProbe.EnsureState();
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.Initialize", ex);
            Entry.Logger.Info($"TradeManager registration failed: {ex}");
        }
    }

    private static void EnsureLobbyHooked()
    {
        var lobby = RunManager.Instance?.RunLobby;
        if (lobby == null || ReferenceEquals(lobby, _hookedLobby)) return;

        UnhookLobby();
        _hookedLobby = lobby;
        lobby.RemotePlayerDisconnected += OnPlayerDisconnected;
    }

    private static void UnhookLobby()
    {
        if (_hookedLobby == null) return;
        _hookedLobby.RemotePlayerDisconnected -= OnPlayerDisconnected;
        _hookedLobby = null;
    }

    private static void OnPlayerDisconnected(ulong playerId)
    {
        if (!RitsuLibSidecarGodotMainLoopScheduling.TryPostToMainLoop(() => HandleDisconnect(playerId)))
        {
            HandleDisconnect(playerId);
        }
    }

    private static void HandleDisconnect(ulong playerId)
    {
        RestSiteTestLog.Event("trade_player_disconnected", new { player = playerId });

        if (IsHost)
        {
            var affected = HostSessions.Values
                .Where(host => host.A == playerId || host.B == playerId)
                .ToList();
            foreach (var host in affected)
                FailHost(host, "Disconnected");
        }

        if (_local != null && (_local.A == playerId || _local.B == playerId))
        {
            AbortLocal("Disconnected", _local.A, _local.B);
            return;
        }

        if (RemoteWaiters.TryGetValue(playerId, out var waiter))
        {
            waiter.TrySetResult(false);
            RemoteWaiters.Remove(playerId);
        }
    }

    public static async Task<bool> OnSelect(Player owner)
    {
        try
        {
            EnsureRunState();
            EnsureLobbyHooked();
            var netId = RunManager.Instance?.NetService?.NetId ?? 0;
            if (owner.NetId == netId)
                return await OnLocalSelect(owner);

            if (RemoteWaiters.TryGetValue(owner.NetId, out var existingWaiter))
                return await existingWaiter.Task;

            var waiter = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            RemoteWaiters[owner.NetId] = waiter;
            RestSiteTestLog.Event("trade_remote_option_wait", new { player = owner.NetId });
            return await waiter.Task;
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.OnSelect", ex);
            RestSiteTestLog.Event("trade_on_select_error", new { player = owner.NetId, error = ex.Message });
            return false;
        }
    }

    private static async Task<bool> OnLocalSelect(Player owner)
    {
        if (_local != null)
        {
            RestSiteTestLog.Event("trade_local_rejoin", new
            {
                player = owner.NetId,
                trade = _local.TradeId,
                a = _local.A,
                b = _local.B,
                initiator = _local.IsInitiator
            });

            if (_local.A == owner.NetId && _local.IsInitiator)
            {
                TradeUi.ShowWindow();
                return await _local.Completion.Task;
            }

            if (_local.B == owner.NetId && !_local.IsInitiator)
            {
                TradeUi.ShowWindow();
                return await _local.Completion.Task;
            }
        }

        var session = new LocalTradeSession
        {
            TradeId = Guid.NewGuid().ToString("N"),
            A = owner.NetId,
            B = 0,
            IsInitiator = true,
            Price = Config.ComputePrice(_tradeCount),
            Share = Config.ShareOf(Config.ComputePrice(_tradeCount))
        };
        _local = session;

        RestSiteTestLog.Event("trade_session_local_start", new
        {
            player = owner.NetId,
            trade = session.TradeId,
            price = session.Price
        });

        TradeUi.ShowPicker(owner, target => BeginInvite(session, owner, target),
            () => AbortLocal("Cancelled"));

        _ = InviteTimeoutAsync(session);
        return await session.Completion.Task;
    }

    private static void BeginInvite(LocalTradeSession session, Player owner, Player target)
    {
        session.B = target.NetId;
        RestSiteTestLog.Event("trade_invite_send", new
        {
            trade = session.TradeId,
            from = owner.NetId,
            to = target.NetId,
            fromGold = owner.Gold,
            toGold = target.Gold,
            price = session.Price,
            share = session.Share
        });

        var message = new TradeNetMessage
        {
            Kind = "invite_request",
            TradeId = session.TradeId,
            From = owner.NetId,
            To = target.NetId,
            A = owner.NetId,
            B = target.NetId,
            Price = session.Price
        };

        if (IsHost)
        {
            _ = HostInviteAsync(message);
        }
        else
        {
            RitsuLibSidecarSyncMessages.SendToHost(RunManager.Instance, Descriptor, message);
        }
    }

    private static void ArmTimeout(LocalTradeSession session)
    {
        if (session.TimeoutStarted) return;
        session.TimeoutStarted = true;
        _ = SelectionTimeoutAsync(session);
    }

    private static async Task SelectionTimeoutAsync(LocalTradeSession session)
    {
        await Task.Delay(TimeSpan.FromSeconds(60));
        if (!ReferenceEquals(_local, session)) return;

        RestSiteTestLog.Event("trade_selection_timeout", new { trade = session.TradeId });
        Cancel();
    }

    private static async Task InviteTimeoutAsync(LocalTradeSession session)
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        if (!ReferenceEquals(_local, session) || session.Started) return;

        RestSiteTestLog.Event("trade_invite_timeout", new { trade = session.TradeId });
        Cancel();
    }

    private static Task HandleWireAsync(RitsuLibSidecarSyncMessageContext<TradeNetMessage> context)
    {
        if (!RitsuLibSidecarGodotMainLoopScheduling.TryPostToMainLoop(
                () => _ = HandleMessageAsync(context.Message, context.SenderNetId)))
        {
            _ = HandleMessageAsync(context.Message, context.SenderNetId);
        }

        return Task.CompletedTask;
    }

    private static async Task HandleMessageAsync(TradeNetMessage message, ulong sender)
    {
        try
        {
            EnsureLobbyHooked();
            RestSiteTestLog.Event("trade_net", new
            {
                kind = message.Kind,
                trade = message.TradeId,
                from = message.From,
                to = message.To,
                sender
            });

            switch (message.Kind)
            {
                case "invite_request" when IsHost:
                    await HostInviteAsync(message);
                    break;
                case "invite" when message.To == LocalNetId:
                    ShowInvite(message);
                    break;
                case "invite_response" when IsHost:
                    await HostInviteResponseAsync(message);
                    break;
                case "start":
                    await OnStartAsync(message);
                    break;
                case "selection" when IsHost:
                    await HostSelectionAsync(message);
                    break;
                case "count":
                    ApplyHostTradeCount(message.TradeCount);
                    break;
                case "state":
                    OnState(message);
                    break;
                case "commit":
                    await OnCommitAsync(message);
                    break;
                case "abort":
                    if (!IsHost && (_local == null || _local.TradeId != message.TradeId))
                    {
                        RestSiteTestLog.Event("trade_abort_stale", new
                        {
                            trade = message.TradeId,
                            localTrade = _local?.TradeId,
                            reason = message.Reason
                        });
                        break;
                    }
                    if (IsHost && !HostSessions.ContainsKey(message.TradeId) &&
                        (_local == null || _local.TradeId != message.TradeId))
                    {
                        RestSiteTestLog.Event("trade_abort_stale", new
                        {
                            trade = message.TradeId,
                            localTrade = _local?.TradeId,
                            reason = message.Reason
                        });
                        break;
                    }

                    if (IsHost && HostSessions.TryGetValue(message.TradeId, out var abortedHost))
                    {
                        var a = abortedHost.A;
                        var b = abortedHost.B;
                        SendAbortTo(a, message.TradeId, message.Reason, a, b);
                        if (b != a) SendAbortTo(b, message.TradeId, message.Reason, a, b);
                        ReleaseHost(abortedHost);
                    }
                    else
                    {
                        AbortLocal(message.Reason, message.A, message.B);
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.HandleMessage", ex);
            RestSiteTestLog.Event("trade_net_error", new { kind = message.Kind, error = ex.Message });
            AbortLocal("Internal");
        }
    }

    private static async Task HostInviteAsync(TradeNetMessage message)
    {
        if (!IsHost) return;
        if (!TryGetPlayers(message.A, message.B, out var a, out var b))
        {
            RejectInvite(message, "NoPartner", null, null);
            return;
        }

        if (HostSessions.ContainsKey(message.TradeId))
        {
            RestSiteTestLog.Event("trade_invite_duplicate", new
            {
                trade = message.TradeId,
                a = message.A,
                b = message.B
            });
            return;
        }
        if (PlayerLocks.ContainsKey(message.A) || PlayerLocks.ContainsKey(message.B))
        {
            var existing = HostSessions.Values.FirstOrDefault(
                session => SamePair(session.A, session.B, message.A, message.B));
            if (existing != null)
            {
                if (message.A == existing.B && message.B == existing.A)
                {
                    HandleMutualInvite(existing, message);
                }
                else
                {
                    RestSiteTestLog.Event("trade_invite_duplicate", new
                    {
                        trade = message.TradeId,
                        first = existing.TradeId,
                        a = message.A,
                        b = message.B
                    });
                }
                return;
            }

            RejectInvite(message, "Busy", a, b);
            return;
        }

        var price = Config.ComputePrice(_tradeCount);
        var share = Config.ShareOf(price);
        if (a.Gold < share || b.Gold < share)
        {
            RejectInvite(message, a.Gold < share ? "NotEnoughGold" : "PartnerNotEnoughGold", a, b);
            return;
        }

        if (!TradeEligibility.HasTradableRelic(a) || !TradeEligibility.HasTradableRelic(b))
        {
            RejectInvite(message, "NoRelic", a, b);
            return;
        }

        if (!HasRestAction(a) || !HasRestAction(b))
        {
            RejectInvite(message, "NoAction", a, b);
            return;
        }

        var host = new HostTradeSession
        {
            TradeId = message.TradeId,
            A = message.A,
            B = message.B,
            Price = price,
            Share = share
        };
        HostSessions[host.TradeId] = host;
        PlayerLocks[host.A] = host.TradeId;
        PlayerLocks[host.B] = host.TradeId;

        if (_local != null && _local.A == message.A)
        {
            _local.B = message.B;
            _local.Price = price;
            _local.Share = share;
        }

        var invite = new TradeNetMessage
        {
            Kind = "invite",
            TradeId = message.TradeId,
            From = message.A,
            To = message.B,
            A = message.A,
            B = message.B,
            Price = price,
            Share = share
        };

        RestSiteTestLog.Event("trade_invite_received", new
        {
            trade = message.TradeId,
            a = message.A,
            b = message.B,
            local = LocalNetId,
            targetIsLocal = message.B == LocalNetId
        });

        if (message.B == LocalNetId)
        {
            ShowInvite(invite);
        }
        else
        {
            RitsuLibSidecarSyncMessages.SendToPeer(RunManager.Instance?.NetService, message.B, Descriptor, invite);
        }

        await Task.CompletedTask;
    }

    private static void ShowInvite(TradeNetMessage message)
    {
        RestSiteTestLog.Event("trade_invite_shown", new
        {
            trade = message.TradeId,
            from = message.From,
            local = LocalNetId
        });

        TradeUi.ShowInvite(message.From, message.Price, message.Share,
            accepted =>
            {
                var response = new TradeNetMessage
                {
                    Kind = "invite_response",
                    TradeId = message.TradeId,
                    From = LocalNetId,
                    To = message.From,
                    A = message.A,
                    B = message.B,
                    Accepted = accepted
                };
                if (IsHost)
                {
                    _ = HostInviteResponseAsync(response);
                }
                else
                {
                    RitsuLibSidecarSyncMessages.SendToHost(RunManager.Instance, Descriptor, response);
                }
            });
    }

    private static async Task HostInviteResponseAsync(TradeNetMessage message)
    {
        if (!HostSessions.TryGetValue(message.TradeId, out var host)) return;

        if (!message.Accepted)
        {
            RestSiteTestLog.Event("trade_invite_declined", new
            {
                trade = host.TradeId,
                a = host.A,
                b = host.B,
                by = message.From
            });
            host.Phase = TradePhase.Aborted;
            SendAbortTo(host.A, host.TradeId, "Declined", host.A, host.B);
            ReleaseHost(host);
            return;
        }

        RestSiteTestLog.Event("trade_invite_accepted", new
        {
            trade = host.TradeId,
            a = host.A,
            b = host.B,
            by = message.From,
            price = host.Price,
            share = host.Share
        });

        host.Phase = TradePhase.Selecting;
        var start = new TradeNetMessage
        {
            Kind = "start",
            TradeId = host.TradeId,
            A = host.A,
            B = host.B,
            From = host.A,
            To = host.B,
            Price = host.Price,
            Share = host.Share,
            Phase = "Selecting"
        };

        RitsuLibSidecarSyncMessages.Broadcast(RunManager.Instance?.NetService, Descriptor, start);

        if (host.A == LocalNetId)
        {
            if (_local != null)
            {
                _local.Price = host.Price;
                _local.Share = host.Share;
                _local.Started = true;
                ArmTimeout(_local);
            }
            TradeUi.ShowWindow();
        }
        else if (host.B == LocalNetId)
        {
            await JoinAsTargetAsync(start);
        }
    }

    private static async Task OnStartAsync(TradeNetMessage message)
    {
        RestSiteTestLog.Event("trade_start_received", new
        {
            trade = message.TradeId,
            a = message.A,
            b = message.B,
            local = LocalNetId
        });

        if (message.A == LocalNetId)
        {
            if (_local == null)
            {
                _local = new LocalTradeSession
                {
                    TradeId = message.TradeId,
                    A = message.A,
                    B = message.B,
                    IsInitiator = true,
                    Price = message.Price,
                    Share = message.Share
                };
            }
            _local.TradeId = message.TradeId;
            _local.B = message.B;
            _local.Price = message.Price;
            _local.Share = message.Share;
            _local.Started = true;
            ArmTimeout(_local);
            TradeUi.ShowWindow();
        }
        else if (message.B == LocalNetId)
        {
            await JoinAsTargetAsync(message);
        }
    }

    private static async Task JoinAsTargetAsync(TradeNetMessage message)
    {
        if (_local != null && _local.TradeId != message.TradeId)
        {
            RestSiteTestLog.Event("trade_target_replaces_local", new
            {
                player = LocalNetId,
                oldTrade = _local.TradeId,
                newTrade = message.TradeId
            });
            _local.Completion.TrySetResult(false);
            _local = null;
        }

        if (_local == null)
        {
            _local = new LocalTradeSession
            {
                TradeId = message.TradeId,
                A = message.A,
                B = message.B,
                IsInitiator = false,
                Price = message.Price,
                Share = message.Share
            };
        }

        _local.TradeId = message.TradeId;
        _local.A = message.A;
        _local.B = message.B;
        _local.IsInitiator = false;
        _local.Price = message.Price;
        _local.Share = message.Share;
        _local.Started = true;
        ArmTimeout(_local);

        try
        {
            var sync = RunManager.Instance?.RestSiteSynchronizer;
            var state = RunManager.Instance?.DebugOnlyGetState();
            var me = state?.Players.FirstOrDefault(p => p.NetId == LocalNetId);
            if (sync == null || me == null)
            {
                AbortLocal("Internal");
                return;
            }

            // The option may be re-added a moment after the commit (or the host may still be
            // refreshing the rest site), so retry briefly before giving up.
            var index = -1;
            for (var attempt = 0; attempt < 10 && index < 0; attempt++)
            {
                index = sync.GetOptionsForPlayer(me).ToList()
                    .FindIndex(option => option is RelicTradeOption);
                if (index < 0) await Task.Delay(100);
            }

            if (index < 0)
            {
                // Without a local option this player has no rest action to spend: fail cleanly
                // instead of leaving the inviter with a popup and no window.
                RestSiteTestLog.Event("trade_target_no_option", new
                {
                    trade = message.TradeId,
                    player = me.NetId
                });
                Cancel();
                return;
            }

            RestSiteTestLog.Event("trade_target_choose_option", new { player = me.NetId, index });
            _ = sync.ChooseLocalOption(index);

            // Show the window directly instead of relying on the option's OnSelect callback:
            // the game may have already consumed the option, which would leave the target with
            // an accepted invite and no trade window.
            TradeUi.ShowWindow();
            RestSiteTestLog.Event("trade_target_window", new
            {
                trade = message.TradeId,
                local = LocalNetId
            });
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.JoinAsTarget", ex);
            AbortLocal("Internal");
        }
    }

    public static void ChooseRelic(int relicIndex)
    {
        var session = _local;
        if (session == null || session.MyConfirmed) return;

        var me = GetPlayer(session.IsInitiator ? session.A : session.B);
        if (me == null || relicIndex < 0 || relicIndex >= me.Relics.Count) return;
        var relic = me.Relics[relicIndex];
        if (!TradeEligibility.IsTradable(relic)) return;

        session.MyIndex = relicIndex;
        session.MyRelicId = relic.Id.Entry;

        RestSiteTestLog.Event("trade_local_select", new
        {
            player = me.NetId,
            index = relicIndex,
            relic = relic.Id.Entry
        });

        SendSelection(confirmed: false);
        TradeUi.UpdateWindow();
    }

    public static void Confirm()
    {
        var session = _local;
        if (session == null || session.MyIndex == null || session.MyConfirmed) return;

        var other = GetPlayer(session.IsInitiator ? session.B : session.A);
        if (other == null) return;

        var my = GetPlayer(session.IsInitiator ? session.A : session.B);
        if (my == null) return;

        if (session.MyIndex < 0 || session.MyIndex >= my.Relics.Count) return;
        var mine = my.Relics[session.MyIndex.Value];
        var theirsIndex = session.OtherIndex;
        if (theirsIndex == null || theirsIndex < 0 || theirsIndex >= other.Relics.Count) return;
        var theirs = other.Relics[theirsIndex.Value];
        if (mine.Rarity != theirs.Rarity) return;

        session.MyConfirmed = true;
        RestSiteTestLog.Event("trade_local_confirm", new
        {
            player = my.NetId,
            relic = mine.Id.Entry,
            other = theirs.Id.Entry
        });

        SendSelection(confirmed: true);
        TradeUi.UpdateWindow();
    }

    public static void Cancel()
    {
        var session = _local;
        if (session == null) return;

        if (IsHost)
        {
            var a = session.A;
            var b = session.B;
            SendAbortTo(a, session.TradeId, "Cancelled", a, b);
            if (b != a) SendAbortTo(b, session.TradeId, "Cancelled", a, b);
            if (HostSessions.TryGetValue(session.TradeId, out var host)) ReleaseHost(host);
            return;
        }

        var message = new TradeNetMessage
        {
            Kind = "abort",
            TradeId = session.TradeId,
            A = session.A,
            B = session.B,
            From = LocalNetId,
            Reason = "Cancelled"
        };

        RitsuLibSidecarSyncMessages.SendToHost(RunManager.Instance, Descriptor, message);
        AbortLocal("Cancelled");
    }

    private static void SendSelection(bool confirmed)
    {
        var session = _local;
        if (session == null || session.MyIndex == null) return;

        var message = new TradeNetMessage
        {
            Kind = "selection",
            TradeId = session.TradeId,
            From = LocalNetId,
            To = IsHost ? LocalNetId : 0,
            A = session.A,
            B = session.B,
            RelicIndex = session.MyIndex.Value,
            RelicId = session.MyRelicId ?? "",
            Confirmed = confirmed
        };

        if (IsHost)
        {
            _ = HostSelectionAsync(message);
        }
        else
        {
            RitsuLibSidecarSyncMessages.SendToHost(RunManager.Instance, Descriptor, message);
        }
    }

    private static async Task HostSelectionAsync(TradeNetMessage message)
    {
        if (!HostSessions.TryGetValue(message.TradeId, out var host)) return;
        if (message.From != host.A && message.From != host.B) return;
        if (host.Phase is TradePhase.Committing or TradePhase.Committed or TradePhase.Aborted) return;

        var player = GetPlayer(message.From);
        if (player == null) return;

        if (message.RelicIndex >= 0 && message.RelicIndex < player.Relics.Count)
        {
            var relic = player.Relics[message.RelicIndex];
            if (!TradeEligibility.IsTradable(relic) || relic.Id.Entry != message.RelicId)
            {
                FailHost(host, "Validation");
                return;
            }

            if (message.From == host.A)
            {
                if (host.ConfirmedA) return;
                host.IndexA = message.RelicIndex;
                host.RelicIdA = message.RelicId;
            }
            else
            {
                if (host.ConfirmedB) return;
                host.IndexB = message.RelicIndex;
                host.RelicIdB = message.RelicId;
            }
        }

        if (message.Confirmed)
        {
            if (message.From == host.A) host.ConfirmedA = true;
            else host.ConfirmedB = true;
        }

        BroadcastState(host);

        if (host.ConfirmedA && host.ConfirmedB)
        {
            await TryCommitAsync(host);
        }
    }

    private static void BroadcastState(HostTradeSession host)
    {
        var state = new TradeNetMessage
        {
            Kind = "state",
            TradeId = host.TradeId,
            A = host.A,
            B = host.B,
            Phase = host.Phase.ToString(),
            Price = host.Price,
            Share = host.Share,
            ConfirmedA = host.ConfirmedA,
            ConfirmedB = host.ConfirmedB,
            RelicIndexA = host.IndexA ?? -1,
            RelicIndexB = host.IndexB ?? -1,
            RelicIdA = host.RelicIdA ?? "",
            RelicIdB = host.RelicIdB ?? ""
        };

        RitsuLibSidecarSyncMessages.Broadcast(RunManager.Instance?.NetService, Descriptor, state);
        OnState(state);
    }

    private static async Task TryCommitAsync(HostTradeSession host)
    {
        if (host.Committing) return;

        await CommitGate.WaitAsync();
        try
        {
            if (host.Committing || !HostSessions.ContainsKey(host.TradeId)) return;

            if (host.IndexA == null || host.IndexB == null)
            {
                FailHost(host, "Validation");
                return;
            }
            if (!TryGetPlayers(host.A, host.B, out var a, out var b))
            {
                FailHost(host, "NoPartner");
                return;
            }
            if (host.IndexA < 0 || host.IndexA >= a.Relics.Count ||
                host.IndexB < 0 || host.IndexB >= b.Relics.Count)
            {
                FailHost(host, "Validation");
                return;
            }

            var relicA = a.Relics[host.IndexA.Value];
            var relicB = b.Relics[host.IndexB.Value];
            if (relicA.Id.Entry != host.RelicIdA || relicB.Id.Entry != host.RelicIdB)
            {
                FailHost(host, "Validation");
                return;
            }
            if (!TradeEligibility.IsTradable(relicA) || !TradeEligibility.IsTradable(relicB))
            {
                FailHost(host, "Validation");
                return;
            }
            if (relicA.Rarity != relicB.Rarity)
            {
                FailHost(host, "SameRarity");
                return;
            }

            // The target may have spent their rest action on another option while the invite
            // was pending; re-check at commit time so a stale invite cannot complete.
            if (!HasRestAction(a) || !HasRestAction(b))
            {
                FailHost(host, "NoAction");
                return;
            }

            var price = Config.ComputePrice(_tradeCount);
            var share = Config.ShareOf(price);
            if (a.Gold < share || b.Gold < share)
            {
                FailHost(host, a.Gold < share ? "NotEnoughGold" : "PartnerNotEnoughGold");
                return;
            }

            if (WouldCreateDuplicate(a, relicA, relicB) || WouldCreateDuplicate(b, relicB, relicA))
            {
                FailHost(host, "PostTradeDuplicate");
                return;
            }

            RestSiteTestLog.Event("trade_commit_begin", new
            {
                trade = host.TradeId,
                a = host.A,
                b = host.B,
                relicA = relicA.Id.Entry,
                relicB = relicB.Id.Entry,
                price,
                share,
                aGold = a.Gold,
                bGold = b.Gold,
                infiniteTrades = Config.InfiniteTrades
            });

            host.Committing = true;
            host.Phase = TradePhase.Committing;
            BroadcastState(host);
            // ToyBox (and similar relics) opens its own reward picker in AfterObtained.
            // Close our modal first so the picker is not hidden behind it — but only when the
            // local player is part of this commit. Closing unconditionally would also close a
            // different trade this host happens to have open (A3-style concurrent trades).
            if (host.A == LocalNetId || host.B == LocalNetId) TradeUi.CloseAll();

            try
            {
                await TransferRelicsAsync(a, b, relicA, relicB, share);

                _tradeCount++;
                host.Price = price;
                host.Share = share;
                host.Phase = TradePhase.Committed;

                // Another pair's commit changed the price. If the host itself is in a
                // different open trade, repaint that window now (the host never receives
                // its own broadcast, so nothing else would refresh it).
                TradeUi.RefreshPrice();

                RestSiteTestLog.Event("trade_result", new
                {
                    trade = host.TradeId,
                    price,
                    share,
                    tradeCount = _tradeCount,
                    a = host.A,
                    b = host.B,
                    aGold = a.Gold,
                    bGold = b.Gold,
                    aRelics = a.Relics.Select(relic => relic.Id.Entry).ToArray(),
                    bRelics = b.Relics.Select(relic => relic.Id.Entry).ToArray()
                });

                var commit = new TradeNetMessage
                {
                    Kind = "commit",
                    TradeId = host.TradeId,
                    A = host.A,
                    B = host.B,
                    Price = price,
                    Share = share,
                    TradeCount = _tradeCount,
                    RelicIndexA = host.IndexA ?? -1,
                    RelicIndexB = host.IndexB ?? -1,
                    RelicIdA = host.RelicIdA ?? "",
                    RelicIdB = host.RelicIdB ?? ""
                };

                RitsuLibSidecarSyncMessages.Broadcast(RunManager.Instance?.NetService, Descriptor, commit);
                var hostMe = GetPlayer(LocalNetId);
                var hostParticipates = hostMe != null && (hostMe.NetId == host.A || hostMe.NetId == host.B);
                if (hostParticipates)
                {
                    ScheduleReAddOption(hostMe!);
                    CompleteLocal(true, host.TradeId);
                }
                CompleteRemoteWaiters(host.A, host.B, true);
                HostSessions.Remove(host.TradeId);
                ReleasePlayerLocks(host);
                ScheduleRestSiteUiRefresh();
                RestSiteTestLog.Event("trade_commit_host", new
                {
                    trade = host.TradeId,
                    a = host.A,
                    b = host.B,
                    relicA = host.RelicIdA,
                    relicB = host.RelicIdB,
                    price,
                    tradeCount = _tradeCount
                });
            }
            catch (Exception ex)
            {
                RestSiteTestLog.Event("trade_commit_error", new
                {
                    trade = host.TradeId,
                    error = ex.GetType().Name + ": " + ex.Message
                });
                ErrorReport.Write("TradeManager.TryCommit", ex);
                FailHost(host, "Internal");
            }
        }
        finally
        {
            CommitGate.Release();
        }
    }

    private static bool SamePair(ulong a1, ulong b1, ulong a2, ulong b2)
        => (a1 == a2 && b1 == b2) || (a1 == b2 && b1 == a2);

    private static void HandleMutualInvite(HostTradeSession existing, TradeNetMessage second)
    {
        RestSiteTestLog.Event("trade_invite_collision", new
        {
            first = existing.TradeId,
            second = second.TradeId,
            firstA = existing.A,
            firstB = existing.B,
            secondA = second.A,
            secondB = second.B,
            phase = existing.Phase.ToString()
        });

        // The first invite wins. Cancel only the second initiator's outgoing
        // session, then re-show the first invite so it cannot be hidden by the abort.
        SendAbortTo(second.A, second.TradeId, "MutualInvite", second.A, second.B);

        if (existing.Phase != TradePhase.Inviting) return;

        var invite = new TradeNetMessage
        {
            Kind = "invite",
            TradeId = existing.TradeId,
            From = existing.A,
            To = existing.B,
            A = existing.A,
            B = existing.B,
            Price = existing.Price,
            Share = existing.Share
        };

        if (existing.B == LocalNetId)
            ShowInvite(invite);
        else
            RitsuLibSidecarSyncMessages.SendToPeer(
                RunManager.Instance?.NetService, existing.B, Descriptor, invite);
    }

    private static void RejectInvite(TradeNetMessage message, string reason, Player? a, Player? b)
    {
        RestSiteTestLog.Event("trade_invite_rejected", new
        {
            trade = message.TradeId,
            reason,
            a = message.A,
            b = message.B,
            aGold = a?.Gold,
            bGold = b?.Gold,
            share = Config.ShareOf(Config.ComputePrice(_tradeCount)),
            aAction = a != null && HasRestAction(a),
            bAction = b != null && HasRestAction(b),
            aRelic = a != null && TradeEligibility.HasTradableRelic(a),
            bRelic = b != null && TradeEligibility.HasTradableRelic(b),
            aLocked = PlayerLocks.ContainsKey(message.A),
            bLocked = PlayerLocks.ContainsKey(message.B)
        });

        SendAbortTo(message.A, message.TradeId, reason, message.A, message.B);
    }

    private static void FailHost(HostTradeSession host, string reason)
    {
        if (!HostSessions.ContainsKey(host.TradeId)) return;
        host.Phase = TradePhase.Aborted;
        var a = host.A;
        var b = host.B;
        SendAbortTo(a, host.TradeId, reason, a, b);
        if (b != a) SendAbortTo(b, host.TradeId, reason, a, b);
        ReleaseHost(host);
    }

    private static void ReleaseHost(HostTradeSession host)
    {
        HostSessions.Remove(host.TradeId);
        ReleasePlayerLocks(host);
    }

    private static void ReleasePlayerLocks(HostTradeSession host)
    {
        if (PlayerLocks.TryGetValue(host.A, out var lockA) && lockA == host.TradeId)
            PlayerLocks.Remove(host.A);
        if (PlayerLocks.TryGetValue(host.B, out var lockB) && lockB == host.TradeId)
            PlayerLocks.Remove(host.B);
    }

    private static void OnState(TradeNetMessage message)
    {
        var session = _local;
        if (session == null || session.TradeId != message.TradeId) return;

        session.Price = message.Price;
        session.Share = message.Share;

        var meIsA = session.IsInitiator;
        var myConfirmed = meIsA ? message.ConfirmedA : message.ConfirmedB;
        var otherConfirmed = meIsA ? message.ConfirmedB : message.ConfirmedA;
        var myIndex = meIsA ? message.RelicIndexA : message.RelicIndexB;
        var otherIndex = meIsA ? message.RelicIndexB : message.RelicIndexA;
        var myId = meIsA ? message.RelicIdA : message.RelicIdB;
        var otherId = meIsA ? message.RelicIdB : message.RelicIdA;

        session.MyConfirmed = myConfirmed;
        session.OtherConfirmed = otherConfirmed;
        if (myIndex >= 0)
        {
            session.MyIndex = myIndex;
            session.MyRelicId = myId;
        }
        if (otherIndex >= 0)
        {
            session.OtherIndex = otherIndex;
            session.OtherRelicId = otherId;
        }

        TradeUi.UpdateWindow();
    }

    private static async Task OnCommitAsync(TradeNetMessage message)
    {
        var session = _local;
        var isMine = session != null && session.TradeId == message.TradeId;
        var me = GetPlayer(LocalNetId);
        var isParticipant = me != null && (me.NetId == message.A || me.NetId == message.B);

        // The host bumps its trade count after every commit. Adopting it here keeps this
        // peer's price in step even when another pair finished the trade.
        SyncTradeCount(message.TradeCount);

        RestSiteTestLog.Event("trade_commit_received", new
        {
            trade = message.TradeId,
            local = LocalNetId,
            hadLocal = session != null,
            localTrade = session?.TradeId
        });
        RestSiteTestLog.Event("trade_price_sync", new
        {
            trade = message.TradeId,
            tradeCount = _tradeCount,
            price = CurrentPrice
        });

        if (isMine)
        {
            session!.Price = message.Price;
            session.Share = message.Share;
        }

        // ToyBox opens a reward picker in AfterObtained; close the trade modal first.
        // A peer busy with a different trade keeps its own window open.
        if (isMine) TradeUi.CloseAll();

        // RelicCmd mutates local run state; it does not replicate by itself.
        // Every peer must apply the same commit to keep its copies of both players in sync.
        var applied = await ApplyCommitLocallyAsync(message);
        RestSiteTestLog.Event("trade_commit_apply_local", new
        {
            trade = message.TradeId,
            applied
        });

        if (isParticipant && me != null)
        {
            ScheduleReAddOption(me);
            CompleteLocal(true, message.TradeId);
            ScheduleRestSiteUiRefresh();
        }
        else
        {
            // Another pair finished. Keep this peer's local session and refresh the open
            // trade window so it shows the price that will actually be charged.
            TradeUi.RefreshPrice();
        }

        CompleteRemoteWaiters(message.A, message.B, true);
        RestSiteTestLog.Event("trade_commit_client", new
        {
            trade = message.TradeId,
            price = message.Price,
            share = message.Share
        });
    }

    private static async Task<bool> ApplyCommitLocallyAsync(TradeNetMessage message)
    {
        var a = GetPlayer(message.A);
        var b = GetPlayer(message.B);
        if (a == null || b == null) return false;

        if (!TryFindRelic(a, message.RelicIndexA, message.RelicIdA, out var relicA)) return false;
        if (!TryFindRelic(b, message.RelicIndexB, message.RelicIdB, out var relicB)) return false;

        try
        {
            await TransferRelicsAsync(a, b, relicA, relicB, message.Share);
            return true;
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.ApplyCommitLocally", ex);
            return false;
        }
    }

    private static async Task TransferRelicsAsync(
        Player a, Player b, RelicModel relicA, RelicModel relicB, int share)
    {
        var saveA = relicA.ToSerializable();
        var saveB = relicB.ToSerializable();

        await RelicCmd.Remove(relicA);
        await RelicCmd.Remove(relicB);

        var newForB = RelicModel.FromSerializable(saveA);
        var newForA = RelicModel.FromSerializable(saveB);

        // Do not await AfterObtained: ToyBox/Kifuda open a reward picker there.
        // The relic is added synchronously before that await; commit can finish
        // while the receiver resolves the pickup reward in its own modal.
        ObtainDetached(newForB, b);
        ObtainDetached(newForA, a);

        await PlayerCmd.LoseGold(share, a, GoldLossType.Spent);
        await PlayerCmd.LoseGold(share, b, GoldLossType.Spent);
    }

    private static void ObtainDetached(RelicModel relic, Player player)
    {
        _ = ObtainDetachedAsync(relic, player);
    }

    private static async Task ObtainDetachedAsync(RelicModel relic, Player player)
    {
        try
        {
            await RelicCmd.Obtain(relic, player);
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.ObtainDetached", ex);
        }
    }

    private static bool TryFindRelic(Player player, int index, string relicId, out RelicModel relic)
    {
        relic = null!;
        if (index >= 0 && index < player.Relics.Count && player.Relics[index].Id.Entry == relicId)
        {
            relic = player.Relics[index];
            return true;
        }

        relic = player.Relics.FirstOrDefault(candidate => candidate.Id.Entry == relicId)!;
        return relic != null;
    }

    private static void AbortLocal(string reason, ulong a = 0, ulong b = 0)
    {
        var session = _local;
        if (session != null)
        {
            a = session.A;
            b = session.B;
            RestSiteTestLog.Event("trade_abort_local", new
            {
                trade = session.TradeId,
                reason
            });
        }

        CompleteLocal(false, session?.TradeId ?? "");
        if (a != 0 || b != 0)
        {
            CompleteRemoteWaiters(a, b, false);
        }

        TradeUi.CloseAll();
    }

    private static void CompleteLocal(bool result, string tradeId = "")
    {
        var session = _local;

        // Only touch the local session when it is the one being completed. Without this a
        // commit from another pair would clear (and close the window of) the trade this peer
        // currently has open.
        if (session != null && tradeId.Length > 0 && session.TradeId != tradeId) return;

        _local = null;
        session?.Completion.TrySetResult(result);
        TradeUi.CloseAll();
    }

    private static void CompleteRemoteWaiters(ulong a, ulong b, bool result)
    {
        foreach (var netId in new[] { a, b })
        {
            if (RemoteWaiters.TryGetValue(netId, out var waiter))
            {
                waiter.TrySetResult(result);
                RemoteWaiters.Remove(netId);
            }
        }
    }

    private static void ScheduleRestSiteUiRefresh()
    {
        // OnSelect completes asynchronously; the game removes the chosen option
        // slightly later. Refresh next frame, then once more after the UI settles.
        Callable.From(RefreshRestSiteUi).CallDeferred();

        var tree = NRestSiteRoom.Instance?.GetTree();
        if (tree == null) return;
        tree.CreateTimer(0.25).Timeout += RefreshRestSiteUi;
        tree.CreateTimer(0.75).Timeout += RefreshRestSiteUi;
    }

    private static void RefreshRestSiteUi()
    {
        try
        {
            var room = NRestSiteRoom.Instance;
            if (room == null) return;
            if (UpdateRestSiteOptionsMethod != null)
                UpdateRestSiteOptionsMethod.Invoke(room, null);
            else
                room.Call("UpdateRestSiteOptions");
            RestSiteTestLog.Event("rest_site_ui_refresh");
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.RefreshRestSiteUi", ex);
            RestSiteTestLog.Event("rest_site_ui_refresh_error", new { error = ex.Message });
        }
    }

    private static void ScheduleReAddOption(Player player)
    {
        if (!Config.InfiniteTrades)
        {
            RestSiteTestLog.Event("trade_readd_skip", new
            {
                player = player.NetId,
                reason = "infinite=false"
            });
            return;
        }

        var state = RunManager.Instance?.DebugOnlyGetState();
        if (state == null)
        {
            RestSiteTestLog.Event("trade_readd_skip", new { player = player.NetId, reason = "no-state" });
            return;
        }

        if (Hook.ShouldDisableRemainingRestSiteOptions(state, player))
        {
            RestSiteTestLog.Event("trade_readd_skip", new { player = player.NetId, reason = "no-action" });
            return;
        }

        // The delayed UI refreshes (0.25s / 0.75s) rebuild the option buttons from the
        // synchronizer's list; add the option first, then re-check after those refreshes so a
        // stale rebuild cannot silently drop it.
        Callable.From(() => AddTradeOption(player, 0)).CallDeferred();

        var tree = NRestSiteRoom.Instance?.GetTree();
        if (tree == null) return;
        tree.CreateTimer(0.4).Timeout += () => AddTradeOption(player, 1);
        tree.CreateTimer(1.0).Timeout += () => AddTradeOption(player, 2);
    }

    private static void AddTradeOption(Player player, int attempt)
    {
        try
        {
            var sync = RunManager.Instance?.RestSiteSynchronizer;
            if (sync == null)
            {
                RestSiteTestLog.Event("trade_readd_skip", new
                {
                    player = player.NetId,
                    reason = "no-sync",
                    attempt
                });
                return;
            }

            var options = sync.GetOptionsForPlayer(player);
            if (options is not List<RestSiteOption> list)
            {
                RestSiteTestLog.Event("trade_readd_skip", new
                {
                    player = player.NetId,
                    reason = "not-a-list",
                    type = options?.GetType().Name,
                    attempt
                });
                return;
            }

            if (list.OfType<RelicTradeOption>().Any()) return;

            list.Add(new RelicTradeOption(player));
            RestSiteTestLog.Event("trade_readd_option", new
            {
                player = player.NetId,
                attempt
            });
            RefreshRestSiteUi();
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.AddTradeOption", ex);
            RestSiteTestLog.Event("trade_readd_error", new { attempt, error = ex.Message });
        }
    }

    private static void SendAbortTo(ulong player, string tradeId, string reason, ulong a = 0, ulong b = 0)
    {
        if ((a == 0 || b == 0) && HostSessions.TryGetValue(tradeId, out var host))
        {
            if (a == 0) a = host.A;
            if (b == 0) b = host.B;
        }

        var message = new TradeNetMessage
        {
            Kind = "abort",
            TradeId = tradeId,
            To = player,
            A = a,
            B = b,
            Reason = reason
        };

        if (player == LocalNetId)
        {
            AbortLocal(reason, a, b);
        }
        else
        {
            RitsuLibSidecarSyncMessages.SendToPeer(RunManager.Instance?.NetService, player, Descriptor, message);
        }

        if (HostSessions.TryGetValue(tradeId, out var abortHost))
        {
            abortHost.Phase = TradePhase.Aborted;
        }
    }

    public static Player? GetPlayer(ulong netId)
    {
        return RunManager.Instance?.DebugOnlyGetState()?.Players.FirstOrDefault(p => p.NetId == netId);
    }

    public static bool HasRestAction(Player player)
    {
        var sync = RunManager.Instance?.RestSiteSynchronizer;
        if (sync == null) return false;
        var options = sync.GetOptionsForPlayer(player);
        return options is { Count: > 0 };
    }

    public static IReadOnlyList<Player> Players =>
        RunManager.Instance?.DebugOnlyGetState()?.Players ?? Array.Empty<Player>();

    public static ulong LocalNetId => RunManager.Instance?.NetService?.NetId ?? 0;

    private static bool IsHost => RunManager.Instance?.NetService?.Type.ToString() == "Host";

    private static bool TryGetPlayers(ulong a, ulong b, out Player pa, out Player pb)
    {
        pa = null!;
        pb = null!;
        var state = RunManager.Instance?.DebugOnlyGetState();
        if (state == null) return false;
        var foundA = state.Players.FirstOrDefault(p => p.NetId == a);
        var foundB = state.Players.FirstOrDefault(p => p.NetId == b);
        if (foundA == null || foundB == null || a == b) return false;
        pa = foundA;
        pb = foundB;
        return true;
    }

    private static bool WouldCreateDuplicate(Player player, RelicModel give, RelicModel receive)
    {
        var ids = player.Relics
            .Where(relic => !ReferenceEquals(relic, give))
            .Select(relic => relic.Id.Entry)
            .Append(receive.Id.Entry)
            .ToList();
        return ids.Count != ids.Distinct().Count();
    }

    /// <summary>
    /// Drops per-run trade state when the RunState instance changes (new run, or a save that
    /// was just loaded). Call it wherever per-run values are read: a load replaces the
    /// RunState object, and without this the trade count and price would stay stale until the
    /// next rest-site click.
    /// </summary>
    internal static void EnsureRunState()
    {
        var state = RunManager.Instance?.DebugOnlyGetState();
        if (state == null || ReferenceEquals(state, _runState)) return;

        var previousCount = _tradeCount;
        var seed = state.Rng.StringSeed;
        int? restored = null;
        try
        {
            restored = TradeRunStore.Load(seed);
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TradeManager.EnsureRunState", ex);
        }

        UnhookLobby();
        _runState = state;
        _tradeCount = restored ?? 0;
        HostSessions.Clear();
        PlayerLocks.Clear();
        _local?.Completion.TrySetResult(false);
        _local = null;
        foreach (var waiter in RemoteWaiters.Values)
            waiter.TrySetResult(false);
        RemoteWaiters.Clear();

        RestSiteTestLog.Event("trade_run_reset", new
        {
            previousCount,
            restored,
            seed,
            players = state.Players.Count,
            act = state.CurrentActIndex,
            floor = state.TotalFloor
        });

        // A peer that loaded the save may have restored a different local value (or none);
        // the host is authoritative, so push its count once per run.
        if (IsHost && _countBroadcastSeed != seed)
        {
            _countBroadcastSeed = seed;
            BroadcastTradeCount();
        }
    }

    private static string _countBroadcastSeed = "";

}
