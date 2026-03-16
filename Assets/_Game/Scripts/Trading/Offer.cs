using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────
//  Offer — one side of a negotiation bid
// ─────────────────────────────────────────────
public enum OfferType { BuyFromMerchant, SellToMerchant, Trade, Information }

[Serializable]
public class Offer
{
    public OfferType  Type;
    public List<Item> ItemsOffered   = new();
    public List<Item> ItemsRequested = new();
    public float      GoldOffered;
    public float      GoldRequested;
    public string     OffererId;
    public long       Timestamp;

    /// <summary>Net gold from the player's perspective (positive = player gains).</summary>
    public float GetNetGoldValue(EconomyEngine economy, SocialTier tier)
    {
        float received = GoldOffered;
        float paid     = GoldRequested;

        if (economy != null)
        {
            foreach (var item in ItemsOffered)
                received += item.GetCurrentValue(economy, tier);
            foreach (var item in ItemsRequested)
                paid += item.GetCurrentValue(economy, tier);
        }

        return received - paid;
    }
}
