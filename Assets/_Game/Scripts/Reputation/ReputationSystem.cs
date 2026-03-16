using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ─────────────────────────────────────────────
//  ReputationSystem — per-merchant opinion of player + gossip
// ─────────────────────────────────────────────
public class ReputationSystem : MonoBehaviour
{
    public static ReputationSystem Instance { get; private set; }

    // Per-merchant score: how each merchant feels about the player (-100..100)
    private readonly Dictionary<string, float> _merchantScores = new();

    // Which tier each merchant belongs to (registered on first access)
    private readonly Dictionary<string, SocialTier> _merchantTiers = new();

    // Gossip links: merchantId → list of neighbour merchantIds (same tier, know each other)
    private readonly Dictionary<string, List<string>> _gossipLinks = new();

    private const float GossipSpreadFraction = 0.3f;  // 30% of delta reaches neighbours
    private const float DailyDecay           = 0.5f;  // drift toward zero each day

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Registration ─────────────────────────────

    /// <summary>Called by DebugBootstrap when merchants are created.</summary>
    public void RegisterMerchant(string merchantId, SocialTier tier)
    {
        if (!_merchantScores.ContainsKey(merchantId)) _merchantScores[merchantId] = 0f;
        _merchantTiers[merchantId] = tier;
        if (!_gossipLinks.ContainsKey(merchantId)) _gossipLinks[merchantId] = new List<string>();
    }

    /// <summary>Declare that two merchants gossip to each other.</summary>
    public void AddGossipLink(string merchantA, string merchantB)
    {
        if (!_gossipLinks.ContainsKey(merchantA)) _gossipLinks[merchantA] = new List<string>();
        if (!_gossipLinks.ContainsKey(merchantB)) _gossipLinks[merchantB] = new List<string>();
        if (!_gossipLinks[merchantA].Contains(merchantB)) _gossipLinks[merchantA].Add(merchantB);
        if (!_gossipLinks[merchantB].Contains(merchantA)) _gossipLinks[merchantB].Add(merchantA);
    }

    // ── Reading ──────────────────────────────────

    public float GetReputation(string merchantId) =>
        _merchantScores.TryGetValue(merchantId, out var s) ? s : 0f;

    /// <summary>Average score from merchants at this tier, mapped to 0..100.</summary>
    public float GetTierReputation(SocialTier tier)
    {
        var atTier = _merchantScores
            .Where(kv => _merchantTiers.TryGetValue(kv.Key, out var t) && t == tier)
            .Select(kv => kv.Value)
            .ToList();

        if (atTier.Count == 0) return 0f;
        float avg = atTier.Average();
        // Remap -100..100 → 0..100
        return Mathf.Clamp((avg + 100f) / 2f, 0f, 100f);
    }

    public float[] GetAllTierReputations()
    {
        var result = new float[5];
        for (int i = 0; i < 5; i++)
            result[i] = GetTierReputation((SocialTier)i);
        return result;
    }

    public List<ReputationPerk> GetUnlockedPerks(string merchantId)
    {
        float score = GetReputation(merchantId);
        var perks = new List<ReputationPerk>();
        if (score >= 20f)  perks.Add(ReputationPerk.PriceTips);
        if (score >= 40f)  perks.Add(ReputationPerk.EarlyAccess);
        if (score >= 60f)  perks.Add(ReputationPerk.RivalWarnings);
        if (score >= 80f)  perks.Add(ReputationPerk.FirstRefusal);
        if (score >= 90f)  perks.Add(ReputationPerk.VoucherOffer);
        return perks;
    }

    // ── Writing ──────────────────────────────────

    public void RecordFairDeal(string merchantId, float delta = 5f)
    {
        Adjust(merchantId, delta);
        SpreadGossip(merchantId, new ReputationEvent
        {
            Description      = "Heard player made a fair deal",
            ReputationDelta  = delta,
            SpreadToNeighbours = true,
            SpreadRadius     = GossipSpreadFraction
        });
    }

    public void RecordUnfairDeal(string merchantId, float delta = -10f)
    {
        Adjust(merchantId, delta);
        SpreadGossip(merchantId, new ReputationEvent
        {
            Description      = "Heard player drove a hard bargain",
            ReputationDelta  = delta,
            SpreadToNeighbours = true,
            SpreadRadius     = GossipSpreadFraction
        });
    }

    public void RecordSoldFake(string merchantId, float delta = -30f)
    {
        Adjust(merchantId, delta);
        // Fake dealing gossip spreads aggressively
        SpreadGossip(merchantId, new ReputationEvent
        {
            Description      = "Heard player sold a fake item",
            ReputationDelta  = delta,
            SpreadToNeighbours = true,
            SpreadRadius     = 0.6f
        });
        Debug.Log($"[Reputation] Fake recorded against {merchantId}. Score: {GetReputation(merchantId):F0}");
    }

    public void RecordFakeDetectedAndReported(string forgerMerchantId)
    {
        // Player caught a fake — good for reputation
        Adjust(forgerMerchantId, 15f);
        SpreadGossip(forgerMerchantId, new ReputationEvent
        {
            Description      = "Player caught a fake — sharp eye",
            ReputationDelta  = 15f,
            SpreadToNeighbours = true,
            SpreadRadius     = GossipSpreadFraction
        });
    }

    public void SpreadGossip(string originMerchantId, ReputationEvent repEvent)
    {
        if (!repEvent.SpreadToNeighbours) return;
        if (!_gossipLinks.TryGetValue(originMerchantId, out var neighbours)) return;

        float spreadDelta = repEvent.ReputationDelta * repEvent.SpreadRadius;
        foreach (var neighbour in neighbours)
            Adjust(neighbour, spreadDelta);
    }

    /// <summary>Called each day end — scores drift slightly toward zero.</summary>
    public void AdvanceDay()
    {
        var keys = new List<string>(_merchantScores.Keys);
        foreach (var key in keys)
            _merchantScores[key] = Mathf.MoveTowards(_merchantScores[key], 0f, DailyDecay);
    }

    // ── Save / Load ──────────────────────────────

    public void LoadReputation(float[] tierRep)
    {
        // Phase 1/2 saves only have tier-level rep — ignore on Phase 3 load
        // (merchant-level rep is now authoritative)
    }

    // ── Internal ─────────────────────────────────

    private void Adjust(string merchantId, float delta)
    {
        if (!_merchantScores.ContainsKey(merchantId)) _merchantScores[merchantId] = 0f;
        _merchantScores[merchantId] = Mathf.Clamp(_merchantScores[merchantId] + delta, -100f, 100f);
        EventBus.Instance?.Publish(new ReputationChangedEvent
        {
            MerchantId = merchantId,
            Delta      = delta
        });
    }
}

// ─────────────────────────────────────────────
//  Supporting types
// ─────────────────────────────────────────────
public enum ReputationPerk { EarlyAccess, PriceTips, RivalWarnings, FirstRefusal, Referrals, VoucherOffer }

[Serializable]
public class ReputationEvent
{
    public string Description;
    public float  ReputationDelta;
    public bool   SpreadToNeighbours;
    public float  SpreadRadius;
}

[Serializable]
public class ReputationRecord
{
    public string MerchantId;
    public float  Delta;
    public string Reason;
    public int    DayNumber;
}
