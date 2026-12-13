namespace RelicTrade.Trade;

internal sealed record TradeConfig(
    bool PriceEnabled,
    int BasePrice,
    int PriceStep,
    bool InfiniteTrades)
{
    public const int DefaultBasePrice = 50;
    public const int DefaultPriceStep = 50;

    public int ComputePrice(int tradeCount)
    {
        if (!PriceEnabled) return 0;
        return BasePrice + PriceStep * tradeCount;
    }

    public int ShareOf(int price) => price / 2;
}
