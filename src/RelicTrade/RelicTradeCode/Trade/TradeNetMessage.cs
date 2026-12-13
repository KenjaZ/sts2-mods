namespace RelicTrade.Trade;

/// <summary>
/// One compact wire message for the internal test build. A single message type keeps
/// the first playable version small; fields are ignored by message kinds that do not use them.
/// </summary>
public sealed class TradeNetMessage
{
    public string Kind { get; set; } = "";
    public string TradeId { get; set; } = "";
    public ulong From { get; set; }
    public ulong To { get; set; }
    public ulong A { get; set; }
    public ulong B { get; set; }

    public int OptionIndex { get; set; } = -1;
    public int RelicIndex { get; set; } = -1;
    public string RelicId { get; set; } = "";
    public int RelicIndexA { get; set; } = -1;
    public int RelicIndexB { get; set; } = -1;
    public string RelicIdA { get; set; } = "";
    public string RelicIdB { get; set; } = "";

    public bool Accepted { get; set; }
    public bool Confirmed { get; set; }
    public bool ConfirmedA { get; set; }
    public bool ConfirmedB { get; set; }

    public string Phase { get; set; } = "";
    public int Price { get; set; }
    public int Share { get; set; }
    public int TradeCount { get; set; }
    public string Reason { get; set; } = "";
}
