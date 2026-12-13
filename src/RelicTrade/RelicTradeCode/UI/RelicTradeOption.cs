using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization;
using RelicTrade.Testing;
using RelicTrade.Trade;
using STS2RitsuLib.Scaffolding.Content;

namespace RelicTrade.UI;

/// <summary>
/// Rest-site "Trade" entry. All strings live in the mod-only trade_ui table; never
/// ship a same-named rest_site_ui/settings_ui table, because that replaces vanilla tables.
/// </summary>
public sealed class RelicTradeOption : RestSiteOption, IModRestSiteOptionCustomTitle
{
    public RelicTradeOption(Player owner) : base(owner)
    {
    }

    public override string OptionId => "RELIC_TRADE";

    public LocString? CustomTitle => new LocString("trade_ui", "OPTION_RELIC_TRADE.name");

    public override bool IsEnabled => TradeEligibility.CanOpen(Owner) && TradeManager.CanAfford(Owner);

    public override LocString Description
    {
        get
        {
            var price = TradeManager.CurrentPrice;
            if (price <= 0)
                return new LocString("trade_ui", "OPTION_RELIC_TRADE.descriptionFree");

            var loc = new LocString("trade_ui", "OPTION_RELIC_TRADE.description");
            loc.Add("Price", price.ToString());
            loc.Add("Share", TradeManager.Config.ShareOf(price).ToString());
            return loc;
        }
    }

    public override Task<bool> OnSelect()
    {
        RestSiteTestLog.Event("trade_option_selected", new
        {
            player = Owner.NetId,
            enabled = IsEnabled
        });

        return TradeManager.OnSelect(Owner);
    }
}
