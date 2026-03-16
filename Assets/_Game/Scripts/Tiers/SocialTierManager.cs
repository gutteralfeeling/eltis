using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ─────────────────────────────────────────────
//  SocialTierManager — tier state, entry checks,
//  hurdle evaluation, downward mobility
// ─────────────────────────────────────────────
public class SocialTierManager : MonoBehaviour
{
    public static SocialTierManager Instance { get; private set; }

    public SocialTier CurrentTier    { get; private set; } = SocialTier.Slums;
    public SocialTier HighestReached { get; private set; } = SocialTier.Slums;

    // TierConfig array indexed by SocialTier int
    private TierConfig[] _tierConfigs;

    // Active runtime hurdles
    private readonly List<TierHurdle> _activeHurdles = new();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Setup ────────────────────────────────────

    /// <summary>Called by DebugBootstrap to inject configs at runtime.</summary>
    public void SetTierConfigs(TierConfig[] configs)
    {
        _tierConfigs = configs;
    }

    public TierConfig GetConfig(SocialTier tier)
    {
        int idx = (int)tier;
        if (_tierConfigs == null || idx >= _tierConfigs.Length) return null;
        return _tierConfigs[idx];
    }

    public TierConfig CurrentConfig => GetConfig(CurrentTier);

    // ── Reputation — delegated to ReputationSystem ──

    public float GetTierReputation(SocialTier tier) =>
        ReputationSystem.Instance != null
            ? ReputationSystem.Instance.GetTierReputation(tier)
            : 0f;

    public float[] GetTierReputations() =>
        ReputationSystem.Instance != null
            ? ReputationSystem.Instance.GetAllTierReputations()
            : new float[5];

    // ── Entry requirements ───────────────────────

    public EntryRequirementResult CheckEntryRequirements(SocialTier targetTier)
    {
        var result = new EntryRequirementResult { IsEligible = true };
        var config = GetConfig(targetTier);
        if (config == null) { result.IsEligible = false; result.UnmetConditions.Add("No config"); return result; }

        var req = config.EntryRequirement;
        if (req == null) return result;   // No requirements = open access

        var p = Player.Instance;

        if (p.Wallet.Gold < req.GoldThreshold)
            result.UnmetConditions.Add($"Need {req.GoldThreshold:F0}g (have {p.Wallet.Gold:F0}g)");

        if (p.Prestige.Score < req.PrestigeThreshold)
            result.UnmetConditions.Add($"Need {req.PrestigeThreshold:F0} prestige (have {p.Prestige.Score:F0})");

        float rep = GetTierReputation(CurrentTier);
        if (rep < req.ReputationThreshold)
            result.UnmetConditions.Add($"Need {req.ReputationThreshold:F0} reputation in {CurrentConfig?.DisplayName} (have {rep:F0})");

        if (p.ActiveLicenceCount < req.RequiredGuildLicences)
            result.UnmetConditions.Add($"Need {req.RequiredGuildLicences} guild licence(s) (have {p.ActiveLicenceCount})");

        if (req.MinAppearance > p.CurrentAppearance)
            result.UnmetConditions.Add($"Need appearance: {req.MinAppearance} (have {p.CurrentAppearance})");

        if (req.RequiresVoucher)
            result.UnmetConditions.Add("Requires a voucher from an existing member");

        if (req.RequiresInvitation)
            result.UnmetConditions.Add("Requires an invitation");

        if (req.RequiresQuestCompletion)
            result.UnmetConditions.Add($"Requires quest: {req.RequiredQuestId}");

        if (req.RequiredLicenceIds != null)
        {
            foreach (var id in req.RequiredLicenceIds)
                if (!p.HasLicence(id))
                    result.UnmetConditions.Add($"Missing licence: {id}");
        }

        result.IsEligible = result.UnmetConditions.Count == 0;
        return result;
    }

    public bool CanAccessTier(SocialTier tier) => CheckEntryRequirements(tier).IsEligible;

    // ── Advancement ──────────────────────────────

    /// <summary>Attempt to move up one tier. Returns false + logs if requirements not met.</summary>
    public bool TryAdvanceTier()
    {
        var next = (SocialTier)((int)CurrentTier + 1);
        if ((int)next > (int)SocialTier.Shadow)
        {
            Debug.Log("[TierManager] Already at maximum tier.");
            return false;
        }

        var result = CheckEntryRequirements(next);
        if (!result.IsEligible)
        {
            Debug.Log($"[TierManager] Cannot advance to {next}: {string.Join(", ", result.UnmetConditions)}");
            return false;
        }

        var previous = CurrentTier;
        CurrentTier = next;
        if ((int)CurrentTier > (int)HighestReached) HighestReached = CurrentTier;

        // Clear expired hurdles from old tier
        _activeHurdles.RemoveAll(h => !h.IsActive);

        Debug.Log($"[TierManager] Advanced: {previous} → {CurrentTier}");
        EventBus.Instance.Publish(new TierUnlockedEvent { NewTier = CurrentTier });

        return true;
    }

    // ── Fallback ─────────────────────────────────

    public void ForceTierDrop(SocialTier targetTier, string reason)
    {
        if (targetTier >= CurrentTier)
        {
            Debug.LogWarning($"[TierManager] ForceTierDrop ignored — target {targetTier} >= current {CurrentTier}");
            return;
        }

        var previous = CurrentTier;
        CurrentTier = targetTier;

        Debug.Log($"[TierManager] Tier drop: {previous} → {CurrentTier} (reason: {reason})");

        EventBus.Instance.Publish(new TierFallbackEvent
        {
            FellTo = CurrentTier,
            Reason = reason
        });

        // Prestige cost for falling a tier
        float prestigeLost = 30f * ((int)previous - (int)CurrentTier);
        Player.Instance.Prestige.Lose(prestigeLost, $"Tier drop: {reason}");

        // Clear hurdles from the higher tier we just lost
        _activeHurdles.RemoveAll(h => !h.IsActive);
    }

    // ── Hurdle Evaluation ────────────────────────

    /// <summary>Called each day end. Rolls for new hurdles and applies expired ones.</summary>
    public void EvaluateDailyHurdles()
    {
        var config = CurrentConfig;
        if (config == null || config.Hurdles == null) return;

        int today = MarketClock.Instance.CurrentDay;

        // Apply consequences to expired hurdles first
        foreach (var hurdle in _activeHurdles.ToList())
        {
            if (hurdle.IsExpired(today))
            {
                Debug.Log($"[TierManager] Hurdle expired (ignored): {hurdle.Config.DisplayName}");
                hurdle.Ignore();
                EventBus.Instance.Publish(new TierHurdleTriggeredEvent { Hurdle = hurdle });
            }
        }

        // Remove resolved/failed/ignored hurdles
        _activeHurdles.RemoveAll(h => !h.IsActive);

        // Roll for new hurdles
        foreach (var hConfig in config.Hurdles)
        {
            // Don't add the same non-recurring hurdle twice
            bool alreadyActive = _activeHurdles.Any(h => h.Config.HurdleId == hConfig.HurdleId);
            if (alreadyActive) continue;

            if (Random.value < hConfig.TriggerChancePerDay)
            {
                var hurdle = new TierHurdle(hConfig, today, deadlineDays: 3);
                _activeHurdles.Add(hurdle);
                Debug.Log($"[TierManager] Hurdle triggered: {hConfig.DisplayName} (deadline day {hurdle.DeadlineDay})");
                EventBus.Instance.Publish(new TierHurdleTriggeredEvent { Hurdle = hurdle });
            }
        }
    }

    public List<TierHurdle> GetActiveHurdles() =>
        _activeHurdles.Where(h => h.IsActive).ToList();

    // ── Debug helpers ────────────────────────────

    /// <summary>Directly inject a hurdle instance (debug/testing only).</summary>
    public void InjectHurdleForDebug(TierHurdle hurdle)
    {
        _activeHurdles.Add(hurdle);
        EventBus.Instance.Publish(new TierHurdleTriggeredEvent { Hurdle = hurdle });
    }

    // ── Save / Load ──────────────────────────────

    public void LoadTier(SocialTier current, SocialTier highest, float[] tierRep)
    {
        CurrentTier    = current;
        HighestReached = highest;
        ReputationSystem.Instance?.LoadReputation(tierRep);
    }
}
