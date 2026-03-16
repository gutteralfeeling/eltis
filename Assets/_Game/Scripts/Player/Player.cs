using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  Player — singleton, owns all player data
// ─────────────────────────────────────────────
public class Player : MonoBehaviour
{
    public static Player Instance { get; private set; }

    public Wallet           Wallet    { get; private set; }
    public Inventory        Inventory { get; private set; }
    public PlayerSkills     Skills    { get; private set; }
    public PlayerPrestige   Prestige  { get; private set; }

    private readonly List<GuildLicence> _licences = new();
    public IReadOnlyList<GuildLicence>  Licences => _licences;

    public AppearanceTier CurrentAppearance { get; private set; } = AppearanceTier.Rags;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Wallet    = new Wallet();
        Inventory = new Inventory(20);
        Skills    = new PlayerSkills();
        Prestige  = new PlayerPrestige();
    }

    // ── Guild Licences ──────────────────────────
    public bool HasLicence(string licenceId) =>
        _licences.Exists(l => l.LicenceId == licenceId && l.IsActive);

    public bool TryPurchaseLicence(GuildLicence licence)
    {
        if (!Wallet.CanAfford(licence.PurchaseCost)) return false;
        Wallet.Debit(licence.PurchaseCost, $"Licence: {licence.DisplayName}");
        licence.IsActive       = true;
        licence.PurchasedOnDay = MarketClock.Instance.CurrentDay;
        _licences.Add(licence);
        return true;
    }

    public void RevokeLicence(string licenceId)
    {
        var lic = _licences.Find(l => l.LicenceId == licenceId);
        if (lic != null) lic.IsActive = false;
    }

    public int ActiveLicenceCount => _licences.FindAll(l => l.IsActive).Count;

    // ── Appearance ──────────────────────────────
    private static readonly float[] AppearanceCosts = { 0, 50, 200, 500, 1500 };

    public bool UpgradeAppearance(AppearanceTier tier)
    {
        if (tier <= CurrentAppearance) return false;
        int idx  = (int)tier;
        float cost = idx < AppearanceCosts.Length ? AppearanceCosts[idx] : 999999f;
        if (!Wallet.Debit(cost, $"Appearance upgrade: {tier}")) return false;
        CurrentAppearance = tier;
        return true;
    }

    // ── Save / Load ─────────────────────────────
    public void LoadFromSave(SaveData data)
    {
        Wallet.LoadFromSave(data.Gold, data.WalletHistory);
        Prestige.LoadFromSave(data.Prestige, data.PrestigeHistory);
        if (data.Skills != null)
            Skills.LoadFromSave(data.Skills.Appraisal, data.Skills.Haggling,
                                data.Skills.Repair,    data.Skills.Network);
        CurrentAppearance = data.Appearance;
        // Inventory items are loaded by DebugBootstrap / scene setup using ItemType assets
    }

    // Starting gold helper (called by bootstrap)
    public void GiveStartingGold(float amount) =>
        Wallet.Credit(amount, "Starting gold");
}

public enum AppearanceTier { Rags, Plain, Respectable, Refined, Distinguished }
