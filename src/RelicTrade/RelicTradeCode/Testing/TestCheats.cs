#if TEST_BUILD
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using RelicTrade.Diagnostics;
using STS2RitsuLib.Networking.Sidecar;

namespace RelicTrade.Testing;

public sealed class TestCheatMessage
{
    public string Kind { get; set; } = "";
    public bool Enabled { get; set; }
}

/// <summary>
/// TEST_BUILD only cheats. Hotkeys are received by the focused game window only.
/// Relic/kill cheats are host/single-player only; relic adds and the auto-1HP toggle
/// are broadcast so every peer applies the same state.
/// </summary>
internal static partial class TestCheats
{
    private static readonly RitsuLibSidecarSyncMessageDescriptor<TestCheatMessage> Descriptor = new(
        ModuleId: "RelicTrade",
        MessageKey: "test_cheat",
        Serialize: static message => JsonSerializer.SerializeToUtf8Bytes(message),
        Deserialize: static bytes => JsonSerializer.Deserialize<TestCheatMessage>(bytes)!,
        Handle: HandleWireAsync,
        ShouldBuffer: true,
        FailurePolicy: RitsuLibSidecarSyncFailurePolicy.BestEffort,
        DispatchLocalOnBroadcast: false,
        ShouldBroadcast: false);

    private static bool _initialized;
    private static bool _autoOneHp;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        var tree = Engine.GetMainLoop() as SceneTree;
        if (tree != null)
        {
            tree.Root.AddChild(new HotkeyNode { Name = "RelicTradeTestCheats" });
        }

        try
        {
            RitsuLibSidecarSyncMessages.Register(Descriptor);
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TestCheats.Register", ex);
        }

        CombatManager.Instance.CombatSetUp += OnCombatSetUp;
        Entry.Logger.Info("[TEST] cheats ready: Ctrl+F6=1HP, Ctrl+F7=kill, Ctrl+F8=relics, Ctrl+F9=auto1HP");
    }

    private static Task HandleWireAsync(RitsuLibSidecarSyncMessageContext<TestCheatMessage> context)
    {
        if (!RitsuLibSidecarGodotMainLoopScheduling.TryPostToMainLoop(
                () => ApplyRemoteCheat(context.Message)))
        {
            ApplyRemoteCheat(context.Message);
        }

        return Task.CompletedTask;
    }

    private static void ApplyRemoteCheat(TestCheatMessage message)
    {
        if (message.Kind == "add_relics")
        {
            _ = AddTestRelicsLocalAsync();
        }
        else if (message.Kind == "auto_hp")
        {
            _autoOneHp = message.Enabled;
            Entry.Logger.Info($"[TEST] auto 1HP = {_autoOneHp} (host broadcast)");
        }
    }

    private static bool CanMutate =>
        RunManager.Instance?.NetService?.Type.ToString() is "Host" or "Singleplayer";

    private static void OnCombatSetUp(CombatState state)
    {
        if (!_autoOneHp) return;

        // Apply locally on every peer before combat begins. Sending a host-only
        // CreatureCmd here would make the clients keep full HP and desync combat.
        SetEnemiesToOneHp(state, allPeers: true);
    }

    private static void SetEnemiesToOneHp(CombatState? state = null, bool allPeers = false)
    {
        if (!allPeers && !CanMutate)
        {
            Entry.Logger.Info("[TEST] only host/singleplayer can change enemy HP.");
            return;
        }

        state ??= CombatManager.Instance.DebugOnlyGetState();
        if (state == null) return;

        var count = 0;
        foreach (var enemy in state.Enemies.Where(enemy => enemy.IsAlive))
        {
            enemy.CurrentHp = 1;
            count++;
        }

        Entry.Logger.Info($"[TEST] 1HP applied locally: role={RunManager.Instance?.NetService?.Type} enemies={count}");
    }

    private static void KillEnemies()
    {
        if (!CanMutate)
        {
            Entry.Logger.Info("[TEST] only host/singleplayer can kill enemies.");
            return;
        }

        var state = CombatManager.Instance.DebugOnlyGetState();
        if (state == null) return;

        var enemies = state.Enemies.Where(enemy => enemy.IsAlive).ToList();
        if (enemies.Count == 0) return;

        _ = KillAsync(enemies);
    }

    private static async Task KillAsync(IReadOnlyCollection<MegaCrit.Sts2.Core.Entities.Creatures.Creature> enemies)
    {
        try
        {
            await CreatureCmd.Kill(enemies, force: true);
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TestCheats.Kill", ex);
        }
    }

    private static void AddTestRelics()
    {
        if (!CanMutate)
        {
            Entry.Logger.Info("[TEST] only host/singleplayer can start the relic broadcast.");
            return;
        }

        _ = AddTestRelicsLocalAsync();
        RitsuLibSidecarSyncMessages.Broadcast(RunManager.Instance?.NetService, Descriptor,
            new TestCheatMessage { Kind = "add_relics" });
        Entry.Logger.Info("[TEST] add_relics broadcast sent.");
    }

    private static async Task AddTestRelicsLocalAsync()
    {
        var state = RunManager.Instance?.DebugOnlyGetState();
        if (state == null) return;

        try
        {
            // Host is the first player in the run state. Both peers apply the same
            // mapping to their local copies so the relic lists stay consistent.
            var host = state.Players.FirstOrDefault();
            foreach (var player in state.Players)
            {
                if (ReferenceEquals(player, host))
                    await AddHostListAsync(player);
                else
                    await AddClientListAsync(player);
            }

            Entry.Logger.Info("[TEST] host/client test relic sets applied locally.");
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TestCheats.AddTestRelicsLocal", ex);
        }
    }

    private static async Task AddHostListAsync(Player player)
    {
        // Common
        await AddIfMissing<Strawberry>(player);
        await AddIfMissing<StrikeDummy>(player);
        await AddIfMissing<Whetstone>(player);

        // Uncommon
        await AddIfMissing<Permafrost>(player);
        await AddIfMissing<Pear>(player);

        // Rare
        await AddIfMissing<OldCoin>(player);

        // Event
        var sword = await AddIfMissing<SwordOfStone>(player);
        if (sword != null) sword.ElitesDefeated = 4;
        await AddIfMissing<Byrdpip>(player);

        // Shop
        await AddIfMissing<MysticLighter>(player);
        await AddIfMissing<Kifuda>(player);

        // Ancient
        await AddIfMissing<LoomingFruit>(player);
        await AddIfMissing<SandCastle>(player);
        await AddIfMissing<ToyBox>(player);
    }

    private static async Task AddClientListAsync(Player player)
    {
        await AddIfMissing<BurningBlood>(player);
        await AddIfMissing<FestivePopper>(player);
        await AddIfMissing<Anchor>(player);
        await AddIfMissing<Vajra>(player);
        await AddIfMissing<GremlinHorn>(player);
        await AddIfMissing<Girya>(player);
        await AddIfMissing<MiniatureTent>(player);
        await AddIfMissing<HandDrill>(player);
        await AddIfMissing<PumpkinCandle>(player);
    }

    private static async Task<T?> AddIfMissing<T>(Player player) where T : RelicModel
    {
        var existing = player.GetRelic<T>();
        if (existing != null) return existing;
        return await RelicCmd.Obtain<T>(player);
    }

    private static void ToggleAutoOneHp()
    {
        if (!CanMutate)
        {
            Entry.Logger.Info("[TEST] only host/singleplayer can toggle auto 1HP.");
            return;
        }

        _autoOneHp = !_autoOneHp;
        RitsuLibSidecarSyncMessages.Broadcast(RunManager.Instance?.NetService, Descriptor,
            new TestCheatMessage { Kind = "auto_hp", Enabled = _autoOneHp });
        Entry.Logger.Info($"[TEST] auto 1HP = {_autoOneHp} (broadcast)");
    }

    private static void HandleKey(InputEventKey key)
    {
        if (!key.Pressed || key.Echo || !key.CtrlPressed) return;

        switch (key.Keycode)
        {
            case Key.F6:
                SetEnemiesToOneHp();
                break;
            case Key.F7:
                KillEnemies();
                break;
            case Key.F8:
                AddTestRelics();
                break;
            case Key.F9:
                ToggleAutoOneHp();
                break;
        }
    }

    private sealed partial class HotkeyNode : Node
    {
        public override void _Ready()
        {
            SetProcessUnhandledKeyInput(true);
        }

        public override void _UnhandledKeyInput(InputEvent @event)
        {
            if (@event is InputEventKey key) HandleKey(key);
        }
    }
}
#endif
