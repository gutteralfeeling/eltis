using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────
//  Enums shared across item system
// ─────────────────────────────────────────────
public enum ItemCategory
{
    Weapon, Armour, Gem, Potion, Food, Cloth, Relic, Document, Container, Contraband
}

public enum ItemCondition { Broken, Poor, Fair, Good, Excellent, Pristine }

public enum InspectionMethod
{
    HoldToLight,
    WeighInHand,
    CheckMakersmark,
    ShakeVigorously,
    ScratchTest,
    UVLight,
    Loupe,
    Scales,
    CheckProvenance
}

// ─────────────────────────────────────────────
//  Item — runtime instance of a tradeable good
// ─────────────────────────────────────────────
public class Item
{
    public string        ItemId                  { get; }
    public ItemType      Type                    { get; }
    public ItemCondition Condition               { get; set; }
    public bool          IsAuthentic             { get; }
    public bool          IsPlayerKnownFake       { get; set; }
    public float         PurchasedFor            { get; set; }
    public string        PurchasedFromMerchantId { get; set; }
    public string        ProvenanceDocumentId    { get; set; }

    public Item(ItemType type, ItemCondition condition = ItemCondition.Good, bool authentic = true)
    {
        ItemId    = Guid.NewGuid().ToString("N").Substring(0, 8);
        Type      = type;
        Condition = condition;
        IsAuthentic = authentic;
    }

    /// <summary>Current market value accounting for tier multiplier and condition.</summary>
    public float GetCurrentValue(EconomyEngine economy, SocialTier tier)
    {
        float price = economy != null
            ? economy.GetCurrentPrice(Type?.ItemTypeId, tier)
            : (Type?.BaseValue ?? 10f);
        return price * GetConditionMultiplier();
    }

    private float GetConditionMultiplier() => Condition switch
    {
        ItemCondition.Broken   => 0.1f,
        ItemCondition.Poor     => 0.4f,
        ItemCondition.Fair     => 0.7f,
        ItemCondition.Good     => 1.0f,
        ItemCondition.Excellent => 1.3f,
        ItemCondition.Pristine  => 1.6f,
        _                      => 1.0f
    };
}

// ─────────────────────────────────────────────
//  Bundle — multiple items sold as one lot
// ─────────────────────────────────────────────
public class Bundle : Item
{
    public List<Item> Contents  { get; }
    public string     BundleName { get; set; }

    public Bundle(List<Item> items, string name)
        : base(null, ItemCondition.Good, true)
    {
        Contents   = new List<Item>(items);
        BundleName = name;
    }
}

// ─────────────────────────────────────────────
//  FakeItem — counterfeit / forgery
// ─────────────────────────────────────────────
public class FakeItem : Item
{
    public float                 ForgeryQuality   { get; }
    public string                ForgerMerchantId { get; }
    public List<InspectionTell>  FakeTells        { get; }

    public FakeItem(ItemType type, float forgeryQuality, string forgerMerchantId)
        : base(type, ItemCondition.Good, authentic: false)
    {
        ForgeryQuality   = forgeryQuality;
        ForgerMerchantId = forgerMerchantId;
        FakeTells        = new List<InspectionTell>();
    }

    /// <summary>Returns true if this inspection method + tool quality reveals the fake.</summary>
    public bool RevealedBy(InspectionMethod method, float toolQuality)
    {
        foreach (var tell in FakeTells)
        {
            if (tell.Method == method)
            {
                float effectiveSkill = Player.Instance.Skills.GetFakeDetectionChance(ForgeryQuality);
                return effectiveSkill + toolQuality * 0.3f >= tell.RequiredSkillToNotice;
            }
        }
        return false;
    }
}

[Serializable]
public class InspectionTell
{
    public InspectionMethod Method;
    public string           Description;
    public float            RequiredSkillToNotice;
}
