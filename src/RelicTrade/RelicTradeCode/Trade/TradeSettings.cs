using JmcModLib.Config;
using JmcModLib.Config.UI;

namespace RelicTrade.Trade;

/// <summary>
/// Configuration is owned by JmcModLib: it scans these static members, persists them,
/// and renders them in the JmcModLib mod-settings screen. No custom settings UI here.
/// </summary>
internal static class TradeSettings
{
    private const string Group = "Relic Trade";

    [Config("Enable trade price",
        group: Group,
        Order = 0,
        LocTable = "trade_ui",
        DisplayNameKey = "TRADE_SETTINGS_PRICE_ENABLED",
        DescriptionKey = "TRADE_SETTINGS_PRICE_ENABLED_DESC",
        GroupKey = "TRADE_SETTINGS_SECTION")]
    [UIToggle]
    public static bool PriceEnabled { get; set; } = true;

    [Config("Base price",
        group: Group,
        Order = 1,
        LocTable = "trade_ui",
        DisplayNameKey = "TRADE_SETTINGS_BASE_PRICE",
        DescriptionKey = "TRADE_SETTINGS_BASE_PRICE_DESC",
        GroupKey = "TRADE_SETTINGS_SECTION")]
    [UISlider(0, 200, 10)]
    public static int BasePrice { get; set; } = TradeConfig.DefaultBasePrice;

    [Config("Price increase",
        group: Group,
        Order = 2,
        LocTable = "trade_ui",
        DisplayNameKey = "TRADE_SETTINGS_PRICE_STEP",
        DescriptionKey = "TRADE_SETTINGS_PRICE_STEP_DESC",
        GroupKey = "TRADE_SETTINGS_SECTION")]
    [UISlider(0, 100, 10)]
    public static int PriceStep { get; set; } = TradeConfig.DefaultPriceStep;

    [Config("Unlimited trades",
        group: Group,
        Order = 3,
        LocTable = "trade_ui",
        DisplayNameKey = "TRADE_SETTINGS_INFINITE",
        DescriptionKey = "TRADE_SETTINGS_INFINITE_DESC",
        GroupKey = "TRADE_SETTINGS_SECTION")]
    [UIToggle]
    public static bool InfiniteTrades { get; set; }

    public static TradeConfig Current => new(
        PriceEnabled,
        RoundTo10(BasePrice),
        RoundTo10(PriceStep),
        InfiniteTrades);

    private static int RoundTo10(int value)
    {
        if (value < 0) return 0;
        if (value > 1_000_000) return 1_000_000;
        return value / 10 * 10;
    }
}
