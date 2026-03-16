using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  EconomyEngine — item pricing with supply/demand + market events
// ─────────────────────────────────────────────
public class EconomyEngine : MonoBehaviour
{
    public static EconomyEngine Instance { get; private set; }

    private readonly Dictionary<string, float>       _basePrices      = new();
    private readonly Dictionary<string, float>       _supplyPressure  = new();
    private readonly List<ActiveMarketEvent>         _activeEvents    = new();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Pricing ──────────────────────────────────

    public float GetCurrentPrice(string itemTypeId, SocialTier tier)
    {
        if (string.IsNullOrEmpty(itemTypeId)) return 10f;

        float basePrice   = GetBasePrice(itemTypeId);
        float tierMult    = GetTierMultiplier(tier);
        float pressure    = _supplyPressure.TryGetValue(itemTypeId, out var p) ? p : 0f;
        float pressMult   = 1f + Mathf.Clamp(pressure, -0.5f, 1f);
        float eventMult   = GetEventMultiplier(itemTypeId);

        return basePrice * tierMult * pressMult * eventMult;
    }

    public void SetBasePrice(string itemTypeId, float price) =>
        _basePrices[itemTypeId] = price;

    private float GetBasePrice(string id) =>
        _basePrices.TryGetValue(id, out var p) ? p : 10f;

    private float GetTierMultiplier(SocialTier tier)
    {
        var config = SocialTierManager.Instance?.GetConfig(tier);
        return config?.ItemValueMultiplier ?? 1f;
    }

    /// <summary>Compound multiplier from all active market events affecting this item.</summary>
    private float GetEventMultiplier(string itemTypeId)
    {
        float mult = 1f;
        foreach (var ev in _activeEvents)
            mult *= ev.GetMultiplierFor(itemTypeId);
        return mult;
    }

    // ── Market events ─────────────────────────────

    public void ApplyMarketEvent(MarketEvent ev)
    {
        int today = MarketClock.Instance != null ? MarketClock.Instance.CurrentDay : 0;
        var active = new ActiveMarketEvent(ev, today);
        _activeEvents.Add(active);

        // Spike supply pressure for affected items
        if (ev.PriceModifiers != null)
        {
            foreach (var mod in ev.PriceModifiers)
            {
                if (!_supplyPressure.ContainsKey(mod.ItemTypeId)) _supplyPressure[mod.ItemTypeId] = 0f;
                _supplyPressure[mod.ItemTypeId] += (mod.Multiplier - 1f) * 0.5f;
            }
        }

        EventBus.Instance.Publish(new MarketEventStartedEvent { Event = ev });
        Debug.Log($"[Economy] Market event started: {ev.DisplayName} (lasts {ev.DurationDays} days)");
    }

    public List<ActiveMarketEvent> GetActiveEvents() => new(_activeEvents);

    private void RemoveExpiredEvents(int currentDay)
    {
        for (int i = _activeEvents.Count - 1; i >= 0; i--)
        {
            if (_activeEvents[i].IsExpired(currentDay))
            {
                EventBus.Instance.Publish(new MarketEventEndedEvent
                    { EventId = _activeEvents[i].Config.EventId });
                Debug.Log($"[Economy] Market event ended: {_activeEvents[i].Config.DisplayName}");
                _activeEvents.RemoveAt(i);
            }
        }
    }

    // ── Supply / demand recording ─────────────────

    public void RecordSale(string itemTypeId, SocialTier tier, float quantity)
    {
        if (!_supplyPressure.ContainsKey(itemTypeId)) _supplyPressure[itemTypeId] = 0f;
        _supplyPressure[itemTypeId] -= quantity * 0.05f;
    }

    public void RecordPurchase(string itemTypeId, SocialTier tier, float quantity)
    {
        if (!_supplyPressure.ContainsKey(itemTypeId)) _supplyPressure[itemTypeId] = 0f;
        _supplyPressure[itemTypeId] += quantity * 0.05f;
    }

    public void DecayPressure(float deltaTime)
    {
        int today = MarketClock.Instance != null ? MarketClock.Instance.CurrentDay : 0;
        RemoveExpiredEvents(today);

        var keys = new List<string>(_supplyPressure.Keys);
        foreach (var key in keys)
            _supplyPressure[key] = Mathf.MoveTowards(_supplyPressure[key], 0f, deltaTime * 0.1f);
    }

    /// <summary>Returns a price modifier based on the player's reputation with this merchant.</summary>
    public float GetMerchantAffinity(string merchantId, string itemTypeId)
    {
        if (ReputationSystem.Instance == null) return 1f;
        float rep = ReputationSystem.Instance.GetReputation(merchantId);
        // Rep 100 → +5% better prices; Rep -100 → -5%
        return 1f + (rep / 100f) * 0.05f;
    }
}
