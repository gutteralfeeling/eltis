using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  SocialTier enum
// ─────────────────────────────────────────────
public enum SocialTier
{
    Slums         = 0,   // The Rat's Bazaar
    Working       = 1,   // Coppergate
    MerchantClass = 2,   // The Exchange
    Noble         = 3,   // The Gilded Hall
    Shadow        = 4    // The Unmarked Door
}

// ─────────────────────────────────────────────
//  TierConfig — ScriptableObject for one tier
// ─────────────────────────────────────────────
[CreateAssetMenu(menuName = "MerchantVR/TierConfig", fileName = "NewTierConfig")]
public class TierConfig : ScriptableObject
{
    [Header("Identity")]
    public SocialTier Tier;
    public string     DisplayName;
    [TextArea] public string Description;
    public Sprite     TierIcon;
    public Material   StallMaterial;
    public GameObject MarketScenePrefab;

    [Header("Economy")]
    public float ItemValueMultiplier = 1f;
    public float RentPerDay          = 5f;
    public int   RentGracePeriodDays = 3;

    [Header("Entry Requirements")]
    public EntryRequirement EntryRequirement;

    [Header("Hurdles")]
    public List<TierHurdleConfig> Hurdles;

    [Header("Merchants")]
    public List<MerchantData> MerchantRoster;
    public int   MinMerchantsPerDay = 2;
    public int   MaxMerchantsPerDay = 5;
    public float FakeItemChance     = 0.05f;

    [Header("Atmosphere")]
    public AudioClip AmbienceLoop;
    public Color     AmbientLightColor = Color.white;
    public float     FogDensity;

    // ── Built-in runtime configs (no SO assets needed for debug) ──────────────

    public static TierConfig CreateSlums()
    {
        var c = CreateInstance<TierConfig>();
        c.Tier              = SocialTier.Slums;
        c.DisplayName       = "The Rat's Bazaar";
        c.Description       = "The lowest rung. Anything goes, but watch your pockets.";
        c.ItemValueMultiplier = 0.8f;
        c.RentPerDay        = 5f;
        c.RentGracePeriodDays = 3;
        c.MinMerchantsPerDay = 2;
        c.MaxMerchantsPerDay = 4;
        c.FakeItemChance    = 0.15f;
        c.EntryRequirement  = new EntryRequirement();  // No requirements — starting tier
        c.Hurdles = new List<TierHurdleConfig>
        {
            TierHurdleConfig.CreateProtectionRacket(),
            TierHurdleConfig.CreateTheft()
        };
        return c;
    }

    public static TierConfig CreateWorking()
    {
        var c = CreateInstance<TierConfig>();
        c.Tier              = SocialTier.Working;
        c.DisplayName       = "Coppergate";
        c.Description       = "The working district. Guilds have eyes here.";
        c.ItemValueMultiplier = 1.0f;
        c.RentPerDay        = 15f;
        c.RentGracePeriodDays = 2;
        c.MinMerchantsPerDay = 3;
        c.MaxMerchantsPerDay = 6;
        c.FakeItemChance    = 0.1f;
        c.EntryRequirement  = new EntryRequirement
        {
            GoldThreshold         = 500f,
            PrestigeThreshold     = 100f,
            ReputationThreshold   = 40f,
            RequiredGuildLicences = 0,
            MinAppearance         = AppearanceTier.Plain
        };
        c.Hurdles = new List<TierHurdleConfig>
        {
            TierHurdleConfig.CreateGuildCompliance(),
            TierHurdleConfig.CreateDebtCollector()
        };
        return c;
    }

    public static TierConfig CreateMerchantClass()
    {
        var c = CreateInstance<TierConfig>();
        c.Tier              = SocialTier.MerchantClass;
        c.DisplayName       = "The Exchange";
        c.Description       = "Serious money changes hands here. Dress accordingly.";
        c.ItemValueMultiplier = 1.5f;
        c.RentPerDay        = 50f;
        c.RentGracePeriodDays = 2;
        c.MinMerchantsPerDay = 4;
        c.MaxMerchantsPerDay = 8;
        c.FakeItemChance    = 0.07f;
        c.EntryRequirement  = new EntryRequirement
        {
            GoldThreshold         = 3000f,
            PrestigeThreshold     = 300f,
            ReputationThreshold   = 60f,
            RequiredGuildLicences = 2,
            MinAppearance         = AppearanceTier.Respectable
        };
        c.Hurdles = new List<TierHurdleConfig>();
        return c;
    }

    public static TierConfig CreateNoble()
    {
        var c = CreateInstance<TierConfig>();
        c.Tier              = SocialTier.Noble;
        c.DisplayName       = "The Gilded Hall";
        c.Description       = "Invitation only. Reputation is everything.";
        c.ItemValueMultiplier = 3f;
        c.RentPerDay        = 200f;
        c.RentGracePeriodDays = 1;
        c.MinMerchantsPerDay = 3;
        c.MaxMerchantsPerDay = 6;
        c.FakeItemChance    = 0.03f;
        c.EntryRequirement  = new EntryRequirement
        {
            GoldThreshold         = 25000f,
            PrestigeThreshold     = 700f,
            ReputationThreshold   = 80f,
            RequiredGuildLicences = 2,
            RequiresVoucher       = true,
            RequiresInvitation    = true,
            MinAppearance         = AppearanceTier.Refined
        };
        c.Hurdles = new List<TierHurdleConfig>();
        return c;
    }

    public static TierConfig CreateShadow()
    {
        var c = CreateInstance<TierConfig>();
        c.Tier              = SocialTier.Shadow;
        c.DisplayName       = "The Unmarked Door";
        c.Description       = "The dark path. High reward, existential risk.";
        c.ItemValueMultiplier = 5f;
        c.RentPerDay        = 500f;
        c.RentGracePeriodDays = 1;
        c.MinMerchantsPerDay = 2;
        c.MaxMerchantsPerDay = 4;
        c.FakeItemChance    = 0.02f;
        c.EntryRequirement  = new EntryRequirement
        {
            RequiresInvitation = true,
            MinAppearance      = AppearanceTier.Distinguished
        };
        c.Hurdles = new List<TierHurdleConfig>();
        return c;
    }
}
