using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  MerchantPersonality enum
// ─────────────────────────────────────────────
public enum MerchantPersonality
{
    Stubborn, Greedy, Desperate, Generous, Paranoid, Cheerful, Secretive, Scheming
}

// ─────────────────────────────────────────────
//  MerchantData — ScriptableObject blueprint
// ─────────────────────────────────────────────
[CreateAssetMenu(menuName = "MerchantVR/Merchant", fileName = "NewMerchant")]
public class MerchantData : ScriptableObject
{
    [Header("Identity")]
    public string              MerchantId;
    public string              DisplayName;
    public MerchantPersonality Personality;
    public SocialTier          HomeTier;

    [Header("Trading Behaviour")]
    public List<ItemAffinity>  ItemAffinities;
    [Range(0f, 1f)]
    public float               BaseHaggleResistance = 0.5f;
    public float               GossipChance         = 0.2f;

    [Header("Forgery")]
    public bool  IsForger;
    public float ForgerSkill;

    [Header("Rivalry")]
    public bool IsRival;

    [Header("Schedule")]
    public List<int> ActiveDays;  // Empty = always available

    [Header("Tier Roles")]
    public bool  IsBroker;
    public float BrokerCutPercent;
    public bool  IsGuildOfficial;
    public bool  IsGangAffiliated;
    public bool  IsNobleContact;

    [Header("Audio")]
    public AudioClip VoiceClip_Greeting;
    public AudioClip VoiceClip_Accept;
    public AudioClip VoiceClip_Reject;
    public AudioClip VoiceClip_Offended;

    // ── Runtime factories (debug use) ─────────

    public static MerchantData CreateDefault(string id, string name,
                                              SocialTier tier, MerchantPersonality personality)
    {
        var d = CreateInstance<MerchantData>();
        d.MerchantId           = id;
        d.DisplayName          = name;
        d.Personality          = personality;
        d.HomeTier             = tier;
        d.BaseHaggleResistance = 0.5f;
        d.GossipChance         = 0.2f;
        d.ItemAffinities       = new List<ItemAffinity>();
        d.ActiveDays           = new List<int>();
        return d;
    }
}

[Serializable]
public class ItemAffinity
{
    public string ItemTypeId;
    public float  BuyMultiplier  = 1f;
    public float  SellMultiplier = 1f;
}
