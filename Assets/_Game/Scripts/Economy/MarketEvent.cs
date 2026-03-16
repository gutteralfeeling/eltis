using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  MarketEventType enum
// ─────────────────────────────────────────────
public enum MarketEventType
{
    War, Famine, Festival, Shortage, Surplus, Plague, Discovery, PoliticalScandal
}

// ─────────────────────────────────────────────
//  PriceModifier — multiplier for one item type
// ─────────────────────────────────────────────
[Serializable]
public class PriceModifier
{
    public string ItemTypeId;
    public float  Multiplier;
}

// ─────────────────────────────────────────────
//  MarketEvent — ScriptableObject definition
// ─────────────────────────────────────────────
[CreateAssetMenu(menuName = "MerchantVR/MarketEvent", fileName = "NewMarketEvent")]
public class MarketEvent : ScriptableObject
{
    public string            EventId;
    public string            DisplayName;
    [TextArea] public string Description;
    public Sprite            Icon;
    public float             DurationDays;
    public MarketEventType   Type;
    public List<PriceModifier> PriceModifiers;
    public float             TriggerChance;
    public SocialTier        MinTierToAffect;

    // ── Debug / runtime factories ─────────────────

    public static MarketEvent CreateFestival()
    {
        var e = CreateInstance<MarketEvent>();
        e.EventId       = "festival";
        e.DisplayName   = "Festival of Commerce";
        e.Description   = "A city-wide celebration. Demand for luxury goods surges.";
        e.DurationDays  = 5f;
        e.Type          = MarketEventType.Festival;
        e.TriggerChance = 0.05f;
        e.MinTierToAffect = SocialTier.Slums;
        e.PriceModifiers = new List<PriceModifier>
        {
            new PriceModifier { ItemTypeId = "gem_ruby",   Multiplier = 1.4f },
            new PriceModifier { ItemTypeId = "cloth_silk", Multiplier = 1.3f }
        };
        return e;
    }

    public static MarketEvent CreateShortage(string itemTypeId, string itemName)
    {
        var e = CreateInstance<MarketEvent>();
        e.EventId       = $"shortage_{itemTypeId}";
        e.DisplayName   = $"{itemName} Shortage";
        e.Description   = $"Supply of {itemName} has dried up. Prices spike.";
        e.DurationDays  = 4f;
        e.Type          = MarketEventType.Shortage;
        e.TriggerChance = 0.08f;
        e.MinTierToAffect = SocialTier.Slums;
        e.PriceModifiers = new List<PriceModifier>
        {
            new PriceModifier { ItemTypeId = itemTypeId, Multiplier = 1.8f }
        };
        return e;
    }

    public static MarketEvent CreateSurplus(string itemTypeId, string itemName)
    {
        var e = CreateInstance<MarketEvent>();
        e.EventId       = $"surplus_{itemTypeId}";
        e.DisplayName   = $"{itemName} Surplus";
        e.Description   = $"The market is flooded with {itemName}. Prices crash.";
        e.DurationDays  = 3f;
        e.Type          = MarketEventType.Surplus;
        e.TriggerChance = 0.08f;
        e.MinTierToAffect = SocialTier.Slums;
        e.PriceModifiers = new List<PriceModifier>
        {
            new PriceModifier { ItemTypeId = itemTypeId, Multiplier = 0.5f }
        };
        return e;
    }
}

// ─────────────────────────────────────────────
//  ActiveMarketEvent — runtime instance of an active event
// ─────────────────────────────────────────────
public class ActiveMarketEvent
{
    public MarketEvent Config   { get; }
    public int         StartDay { get; }
    public int         EndDay   { get; }

    public ActiveMarketEvent(MarketEvent config, int startDay)
    {
        Config   = config;
        StartDay = startDay;
        EndDay   = startDay + Mathf.RoundToInt(config.DurationDays);
    }

    public bool IsExpired(int currentDay) => currentDay > EndDay;

    public float GetMultiplierFor(string itemTypeId)
    {
        if (Config.PriceModifiers == null) return 1f;
        var mod = Config.PriceModifiers.Find(m => m.ItemTypeId == itemTypeId);
        return mod?.Multiplier ?? 1f;
    }
}
