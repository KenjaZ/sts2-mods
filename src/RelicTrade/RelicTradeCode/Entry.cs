using System.Reflection;
using HarmonyLib;
using JmcModLib.Config;
using JmcModLib.Core;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using RelicTrade.Diagnostics;
using RelicTrade.Integration;
using RelicTrade.Testing;
using RelicTrade.Trade;
using RelicTrade.UI;
using STS2RitsuLib;
using STS2RitsuLib.Interop;

namespace RelicTrade;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    public const string ModId = "RelicTrade";

    public static Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        ErrorReport.Install();

        try
        {
            var assembly = Assembly.GetExecutingAssembly();

            ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);
            RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);

            var harmony = new Harmony(ModId);
            harmony.PatchAll(assembly);

            // Display-only indicator in the native top bar; hidden outside multiplayer runs.
            TopBarStatus.Initialize();
            TopBarTipPatch.Install(harmony);

            // JmcModLib scans [Config] members, persists them, and renders the mod settings page.
            ModRegistry.Register(true, ModId, "Relic Trade", ErrorReport.ModVersion, assembly)?.Done();
            Logger.Info($"JmcModLib config entries: {ConfigManager.GetEntries(assembly).Count}");

#if TEST_BUILD
            TestCheats.Initialize();
#endif
            TradeManager.Initialize();

            Logger.Info($"{ModId} {ErrorReport.ModVersion} initialized.");
        }
        catch (Exception ex)
        {
            ErrorReport.Write("Entry.Initialize", ex);
            Logger.Info($"{ModId} initialization failed: {ex}");
            throw;
        }
    }
}
