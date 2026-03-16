using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  RivalMerchant — autonomous competitor NPC
// ─────────────────────────────────────────────
public class RivalMerchant : Merchant
{
    [Header("Rival Settings")]
    public float AggressivenessLevel = 0.6f;  // 0..1 — how often it competes
    public float WealthLevel         = 200f;  // Gold budget per day

    private float _goldSpentToday;

    /// <summary>
    /// Called each day end. Scans active merchants for items to snap up before the player.
    /// Does not run a NegotiationSession — directly executes purchases.
    /// </summary>
    public void EvaluateMarket(List<Merchant> availableMerchants)
    {
        _goldSpentToday = 0f;

        foreach (var seller in availableMerchants)
        {
            if (seller == this) continue;
            if (!seller.IsAvailableToday) continue;

            var stock = seller.Stock.GetAllItems();
            foreach (var item in stock)
            {
                if (_goldSpentToday >= WealthLevel) return;  // Out of budget

                float price = seller.GetAskingPrice(item);
                if (WillCompeteFor(item, price))
                    ExecuteRivalPurchase(seller, item, price);
            }
        }
    }

    public bool WillCompeteFor(Item item, float playerBid)
    {
        if (!IsAvailableToday) return false;
        if (_goldSpentToday + playerBid > WealthLevel) return false;

        // Aggressiveness + random roll
        float roll = Random.value;
        return roll < AggressivenessLevel * 0.4f;  // Max ~40% chance per item
    }

    private void ExecuteRivalPurchase(Merchant seller, Item item, float price)
    {
        if (!seller.Stock.RemoveItem(item)) return;

        _goldSpentToday += price;

        EventBus.Instance.Publish(new RivalGrabbedDealEvent
        {
            RivalId = Data.MerchantId,
            Item    = item
        });

        Debug.Log($"[Rival] {Data.DisplayName} grabbed {item.Type?.DisplayName ?? "item"} " +
                  $"from {seller.Data.DisplayName} for ~{price:F0}g");
    }
}
