using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  Merchant — runtime NPC merchant
// ─────────────────────────────────────────────
public class Merchant : MonoBehaviour
{
    public MerchantData Data              { get; private set; }
    public Inventory    Stock             { get; private set; }
    public float        GoldOnHand        { get; private set; }
    public bool         IsAvailableToday  { get; private set; }
    public bool         IsInNegotiation   { get; set; }

    // Relationship memory
    public float             PlayerRelationshipScore { get; private set; }  // -100..100
    private readonly List<Transaction> _transactionMemory = new();
    public IReadOnlyList<Transaction>  TransactionMemory => _transactionMemory;

    public void Initialise(MerchantData data)
    {
        Data              = data;
        Stock             = new Inventory(10);
        GoldOnHand        = Random.Range(80f, 300f);
        IsAvailableToday  = true;
        IsInNegotiation   = false;
    }

    public void RefreshDailyStock(SocialTier tier)
    {
        // Availability: if ActiveDays list is non-empty, only present on those days
        int today = MarketClock.Instance.CurrentDay;
        IsAvailableToday = Data.ActiveDays == null || Data.ActiveDays.Count == 0
                           || Data.ActiveDays.Contains(today % 7);

        if (!IsAvailableToday) return;

        // Replenish gold
        GoldOnHand = Random.Range(80f, 300f) * SocialTierManager.Instance.GetConfig(tier)?.ItemValueMultiplier ?? 1f;

        // Stock is replenished by DebugBootstrap / Market spawner
        IsInNegotiation = false;
    }

    // ── Pricing ──────────────────────────────────

    public float GetAskingPrice(Item item)
    {
        float value = item.GetCurrentValue(EconomyEngine.Instance, SocialTierManager.Instance.CurrentTier);
        // Merchants ask above market value
        float markup = GetPersonalityMarkup();
        float affinity = GetAffinityMultiplier(item.Type?.ItemTypeId);
        return value * (1.15f + markup) * affinity;
    }

    public float GetMinimumAcceptPrice(Item item)
    {
        float value = item.GetCurrentValue(EconomyEngine.Instance, SocialTierManager.Instance.CurrentTier);
        float markup = GetPersonalityMarkup();
        // Minimum they'll accept when selling to player
        return value * (0.85f + markup * 0.5f);
    }

    public float GetMaximumPayPrice(Item item)
    {
        float value = item.GetCurrentValue(EconomyEngine.Instance, SocialTierManager.Instance.CurrentTier);
        float affinity = GetAffinityMultiplier(item.Type?.ItemTypeId);
        // Maximum they'll pay when buying from player
        return value * (0.9f + Data.BaseHaggleResistance * 0.2f) * affinity;
    }

    public void RecordTransaction(Transaction t)
    {
        _transactionMemory.Add(t);
        if (_transactionMemory.Count > 20) _transactionMemory.RemoveAt(0);

        // Relationship update
        if (t.PlayerProfit > 0)
            PlayerRelationshipScore = Mathf.Clamp(PlayerRelationshipScore - 2f, -100f, 100f);
        else
            PlayerRelationshipScore = Mathf.Clamp(PlayerRelationshipScore + 3f, -100f, 100f);
    }

    private float GetPersonalityMarkup() => Data.Personality switch
    {
        MerchantPersonality.Greedy    =>  0.15f,
        MerchantPersonality.Desperate => -0.15f,
        MerchantPersonality.Stubborn  =>  0.1f,
        MerchantPersonality.Generous  => -0.1f,
        _                             =>  0f
    };

    private float GetAffinityMultiplier(string itemTypeId)
    {
        if (string.IsNullOrEmpty(itemTypeId) || Data.ItemAffinities == null) return 1f;
        var aff = Data.ItemAffinities.Find(a => a.ItemTypeId == itemTypeId);
        return aff?.BuyMultiplier ?? 1f;
    }

    public void AddStock(Item item) => Stock.AddItem(item);
}
