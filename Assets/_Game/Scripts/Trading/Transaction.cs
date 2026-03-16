using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────
//  Transaction — completed deal record
// ─────────────────────────────────────────────
[Serializable]
public class Transaction
{
    public string       TransactionId      { get; }
    public string       BuyerId            { get; }
    public string       SellerId           { get; }
    public List<Item>   ItemsSold          { get; }
    public float        GoldExchanged      { get; }
    public float        PlayerProfit       { get; }
    public bool         ContainedFakeItem  { get; }
    public bool         FakeWasDetected    { get; }
    public SocialTier   TierOccurredIn     { get; }
    public long         Timestamp          { get; }
    public int          DayNumber          { get; }

    public Transaction(string buyerId, string sellerId, List<Item> items,
                       float goldExchanged, float playerProfit,
                       SocialTier tier, bool containedFake = false, bool fakeDetected = false)
    {
        TransactionId     = Guid.NewGuid().ToString("N").Substring(0, 8);
        BuyerId           = buyerId;
        SellerId          = sellerId;
        ItemsSold         = new List<Item>(items ?? new List<Item>());
        GoldExchanged     = goldExchanged;
        PlayerProfit      = playerProfit;
        TierOccurredIn    = tier;
        ContainedFakeItem = containedFake;
        FakeWasDetected   = fakeDetected;
        Timestamp         = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        DayNumber         = MarketClock.Instance != null ? MarketClock.Instance.CurrentDay : 0;
    }
}
