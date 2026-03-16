using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ─────────────────────────────────────────────
//  TipType enum
// ─────────────────────────────────────────────
public enum TipType
{
    MerchantNeedsItem,
    MerchantOversupplied,
    PriceSpikeComing,
    ForgerActive,
    RivalWeakness,
    HurdleWarning,
    TierOpportunity
}

// ─────────────────────────────────────────────
//  Tip — an actionable piece of market intelligence
// ─────────────────────────────────────────────
[Serializable]
public class Tip
{
    public string    TipId;
    public TipType   Type;
    public string    TargetMerchantId;
    public string    TargetItemTypeId;
    public string    Description;
    public float     GoldValue;
    public int       ExpiresOnDay;
    public float     Accuracy;         // 0..1 — how reliable this tip actually is
    public SocialTier RelevantTier;
    public bool      IsPurchased;

    public static Tip Create(TipType type, string description, SocialTier tier,
                             string merchantId = "", string itemTypeId = "",
                             float goldValue = 10f, float accuracy = 0.75f, int lifespanDays = 3)
    {
        int currentDay = MarketClock.Instance != null ? MarketClock.Instance.CurrentDay : 0;
        return new Tip
        {
            TipId            = Guid.NewGuid().ToString("N").Substring(0, 6),
            Type             = type,
            TargetMerchantId = merchantId,
            TargetItemTypeId = itemTypeId,
            Description      = description,
            GoldValue        = goldValue,
            ExpiresOnDay     = currentDay + lifespanDays,
            Accuracy         = accuracy,
            RelevantTier     = tier
        };
    }
}

// ─────────────────────────────────────────────
//  InformationNetwork — tip pool / intel broker
// ─────────────────────────────────────────────
public class InformationNetwork : MonoBehaviour
{
    public static InformationNetwork Instance { get; private set; }

    private readonly List<Tip> _tips = new();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Querying ─────────────────────────────────

    public List<Tip> GetAvailableTips(SocialTier tier) =>
        _tips.Where(t => t.RelevantTier == tier && !t.IsPurchased).ToList();

    public List<Tip> GetAllTips() => new(_tips);

    // ── Adding ───────────────────────────────────

    public void AddTip(Tip tip)
    {
        if (tip == null) return;
        // Don't add duplicate tips about the same merchant/item
        bool dup = _tips.Any(t => t.Type == tip.Type &&
                                   t.TargetMerchantId == tip.TargetMerchantId &&
                                   t.TargetItemTypeId == tip.TargetItemTypeId);
        if (!dup)
        {
            _tips.Add(tip);
            Debug.Log($"[Intel] New tip: {tip.Description}");
        }
    }

    // ── Purchasing ───────────────────────────────

    public Tip BuyTip(string tipId, float goldCost)
    {
        var tip = _tips.Find(t => t.TipId == tipId);
        if (tip == null || tip.IsPurchased) return null;
        if (!Player.Instance.Wallet.Debit(goldCost, $"Intel: {tip.Description}")) return null;
        tip.IsPurchased = true;
        return tip;
    }

    // ── Discovery ────────────────────────────────

    /// <summary>Chance each day that player overhears a free tip from ambient conversation.</summary>
    public void OverhearGossip(SocialTier tier)
    {
        if (UnityEngine.Random.value > 0.25f) return;  // 25% chance each day

        var merchants = FindObjectsByType<Merchant>(FindObjectsSortMode.None)
            .Where(m => m.Data.HomeTier == tier && m.IsAvailableToday)
            .ToList();
        if (merchants.Count == 0) return;

        var m = merchants[UnityEngine.Random.Range(0, merchants.Count)];
        var items = m.Stock.GetAllItems();
        if (items.Count == 0) return;

        var item = items[UnityEngine.Random.Range(0, items.Count)];
        var tip = Tip.Create(
            type:        TipType.MerchantNeedsItem,
            description: $"Overheard: {m.Data.DisplayName} is short on {item.Type?.DisplayName ?? "goods"}",
            tier:        tier,
            merchantId:  m.Data.MerchantId,
            itemTypeId:  item.Type?.ItemTypeId,
            goldValue:   0f,
            accuracy:    0.6f,
            lifespanDays: 2
        );
        tip.IsPurchased = true;  // Free overhear = immediately "purchased"
        AddTip(tip);
    }

    // ── Ageing ───────────────────────────────────

    public void AgeTips(int daysPassed)
    {
        int today = MarketClock.Instance != null ? MarketClock.Instance.CurrentDay : 0;
        int removed = _tips.RemoveAll(t => today > t.ExpiresOnDay);
        if (removed > 0) Debug.Log($"[Intel] {removed} tip(s) expired.");
    }

    public bool SellIntel(string tipId, string buyerMerchantId, float goldAsked)
    {
        var tip = _tips.Find(t => t.TipId == tipId && t.IsPurchased);
        if (tip == null) return false;
        Player.Instance.Wallet.Credit(goldAsked, $"Sold intel to {buyerMerchantId}");
        _tips.Remove(tip);
        return true;
    }
}
