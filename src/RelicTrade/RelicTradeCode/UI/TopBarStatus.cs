using MegaCrit.Sts2.Core.Runs;
using RelicTrade.Diagnostics;
using RelicTrade.Trade;
using STS2RitsuLib.TopBar;

namespace RelicTrade.UI;

/// <summary>
/// Display-only top-bar indicator: the swap icon plus the gold the next trade will cost.
/// It is built on RitsuLib's native top-bar action button, so the frame, the count badge,
/// the count-bump animation and the hover tip anchor are all vanilla.
/// </summary>
internal static class TopBarStatus
{
    internal const string IconPath = "res://images/ui/trade/icon_swap.png";

    private const string LocalStem = "trade_price";

    private static string? _buttonId;

    /// <summary>Registered global button id, used to recognise our node in patches.</summary>
    internal static string? ButtonId => _buttonId;

    public static void Initialize()
    {
        try
        {
            var definition = ModTopBarButtonRegistry.For(Entry.ModId).RegisterOwned(
                LocalStem,
                new ModTopBarButtonSpec
                {
                    IconPath = IconPath,
                    Order = 10,
                    Offset = default,
                    // Display-only: RitsuLib requires a click handler, so keep it a no-op.
                    OnClick = static _ => { },
                    VisibleWhen = static _ => IsMultiplayerRun,
                    CountProvider = static _ =>
                    {
                        if (!IsMultiplayerRun) return -1;
                        // Polled every frame: a loaded save must not leave the old price shown.
                        TradeManager.EnsureRunState();
                        return TradeManager.CurrentPrice;
                    }
                });

            _buttonId = definition.Id;
            Entry.Logger.Info($"Top bar price indicator registered as {definition.Id}.");
        }
        catch (Exception ex)
        {
            ErrorReport.Write("TopBarStatus.Initialize", ex);
            Entry.Logger.Info($"Top bar price indicator registration failed: {ex}");
        }
    }

    /// <summary>
    /// Single-player runs cannot trade, so the indicator stays hidden there.
    /// The predicate runs every frame, hence the cheap check.
    /// </summary>
    internal static bool IsMultiplayerRun
    {
        get
        {
            try
            {
                var state = RunManager.Instance?.DebugOnlyGetState();
                return state != null && state.Players.Count > 1;
            }
            catch
            {
                return false;
            }
        }
    }
}
