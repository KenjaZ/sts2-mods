using System.Diagnostics;
using System.Runtime.CompilerServices;
using Godot;
using RelicTrade.Trade;

namespace RelicTrade.Testing;

/// <summary>
/// TEST_BUILD only: the single place gameplay/UI code calls to publish test targets.
///
/// Every method carries [Conditional("TEST_BUILD")], so release builds contain neither the
/// calls nor any behaviour — the UI code stays free of #if noise and the shipping DLL has
/// no test hooks at all.
/// </summary>
internal static class UiProbe
{
    private static bool _stateRequested;

    /// <summary>Publish TradeManager's state JSON once (queryable via TestPilot `query states`).</summary>
    [Conditional("TEST_BUILD")]
    public static void EnsureState()
    {
#if TEST_BUILD
        if (_stateRequested) return;
        // Mod load order is not guaranteed: retry on later calls until the bridge is there.
        if (!TestPilotLink.Available) return;
        _stateRequested = true;
        TestPilotLink.RegisterState("RelicTrade", TradeManager.DescribeStateForTest);
#endif
    }

    /// <summary>Register a control under a stable id, with optional JSON data for the test.</summary>
    [Conditional("TEST_BUILD")]
    public static void Register(Node? node, string id, string kind, object? data = null)
    {
#if TEST_BUILD
        TestPilotLink.Register(node, id, kind, data);
#endif
    }
}
