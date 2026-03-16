using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  HurdleType enum
// ─────────────────────────────────────────────
public enum HurdleType
{
    // Tier 0 — Slums
    ProtectionRacket,
    Theft,
    BackingOut,

    // Tier 1 — Working
    GuildCompliance,
    FakeExposure,
    DebtCollector,

    // Tier 2 — Merchant Class
    DressCode,
    BrokerCut,
    MarketManipulation,
    SocialEvent,

    // Tier 3 — Noble
    InvitationRevoked,
    LegalExposure,
    TheLongCon,
    Framing,

    // Tier 4 — Shadow
    AuthorityRaid,
    Informant,
    Betrayal
}

public enum HurdleState { Active, Resolved, Failed, Ignored }

// ─────────────────────────────────────────────
//  TierHurdleConfig — ScriptableObject definition
// ─────────────────────────────────────────────
[CreateAssetMenu(menuName = "MerchantVR/TierHurdleConfig", fileName = "NewTierHurdle")]
public class TierHurdleConfig : ScriptableObject
{
    public string       HurdleId;
    public string       DisplayName;
    public HurdleType   Type;
    [TextArea] public string Description;

    [Range(0f, 1f)]
    public float TriggerChancePerDay;
    public bool  IsRecurring;

    [Header("Consequences (applied on Fail or Ignore)")]
    public float GoldConsequence;
    public float ReputationConsequence;
    public float PrestigeConsequence;
    public bool  CanCauseTierDrop;

    [Header("Resolution")]
    public float        ResolutionGoldCost;   // Gold required to resolve (e.g. protection payment)
    public List<string> ResolutionOptions;

    // ── Built-in configs (used by DebugBootstrap without SO assets) ──────────

    public static TierHurdleConfig CreateProtectionRacket()
    {
        var c = CreateInstance<TierHurdleConfig>();
        c.HurdleId               = "protection_racket";
        c.DisplayName            = "Protection Racket";
        c.Type                   = HurdleType.ProtectionRacket;
        c.Description            = "The local gang demands their weekly cut. Pay or face consequences.";
        c.TriggerChancePerDay    = 1f / 6f;  // Roughly every 5-7 days
        c.IsRecurring            = true;
        c.GoldConsequence        = 30f;
        c.ReputationConsequence  = 10f;
        c.PrestigeConsequence    = 5f;
        c.CanCauseTierDrop       = false;
        c.ResolutionGoldCost     = 15f;
        return c;
    }

    public static TierHurdleConfig CreateTheft()
    {
        var c = CreateInstance<TierHurdleConfig>();
        c.HurdleId               = "theft";
        c.DisplayName            = "Theft";
        c.Type                   = HurdleType.Theft;
        c.Description            = "Someone has targeted your stall. One item will go missing if unattended.";
        c.TriggerChancePerDay    = 0.1f;
        c.IsRecurring            = true;
        c.GoldConsequence        = 20f;
        c.ReputationConsequence  = 0f;
        c.PrestigeConsequence    = 0f;
        c.CanCauseTierDrop       = false;
        c.ResolutionGoldCost     = 0f;
        return c;
    }

    public static TierHurdleConfig CreateGuildCompliance()
    {
        var c = CreateInstance<TierHurdleConfig>();
        c.HurdleId               = "guild_compliance";
        c.DisplayName            = "Guild Compliance Check";
        c.Type                   = HurdleType.GuildCompliance;
        c.Description            = "A guild inspector is checking licences. You must hold valid licences for all categories sold.";
        c.TriggerChancePerDay    = 0.15f;
        c.IsRecurring            = true;
        c.GoldConsequence        = 50f;
        c.ReputationConsequence  = 20f;
        c.PrestigeConsequence    = 10f;
        c.CanCauseTierDrop       = false;
        c.ResolutionGoldCost     = 0f;
        return c;
    }

    public static TierHurdleConfig CreateDebtCollector()
    {
        var c = CreateInstance<TierHurdleConfig>();
        c.HurdleId               = "debt_collector";
        c.DisplayName            = "Debt Collector";
        c.Type                   = HurdleType.DebtCollector;
        c.Description            = "Old slum debts have followed you up. Pay now or lose prestige.";
        c.TriggerChancePerDay    = 0.5f;   // High chance on days 1-3 of Tier 1
        c.IsRecurring            = false;
        c.GoldConsequence        = 80f;
        c.ReputationConsequence  = 25f;
        c.PrestigeConsequence    = 15f;
        c.CanCauseTierDrop       = true;
        c.ResolutionGoldCost     = 80f;
        return c;
    }
}
