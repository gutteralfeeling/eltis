using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  SaveSystem — JsonUtility-based persistence
// ─────────────────────────────────────────────
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private string GetPath(string slot) =>
        Path.Combine(Application.persistentDataPath, $"save_{slot}.json");

    public bool SaveExists(string slot = "default") => File.Exists(GetPath(slot));

    public void SaveGame(string slot = "default")
    {
        var data = BuildSaveData();
        File.WriteAllText(GetPath(slot), JsonUtility.ToJson(data, prettyPrint: true));
        Debug.Log($"[SaveSystem] Saved to {GetPath(slot)}");
    }

    public void LoadGame(string slot = "default")
    {
        var path = GetPath(slot);
        if (!File.Exists(path)) { Debug.LogWarning("[SaveSystem] No save found."); return; }
        var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        ApplySaveData(data);
        Debug.Log("[SaveSystem] Loaded.");
    }

    private SaveData BuildSaveData()
    {
        var p = Player.Instance;
        var pm = ProgressionManager.Instance;
        var tm = SocialTierManager.Instance;

        return new SaveData
        {
            CurrentDay      = MarketClock.Instance.CurrentDay,
            CurrentTier     = tm.CurrentTier,
            HighestTier     = tm.HighestReached,
            Gold            = p.Wallet.Gold,
            Prestige        = p.Prestige.Score,
            PrestigeHistory = p.Prestige.GetHistory(),
            WalletHistory   = p.Wallet.GetHistory(),
            Appearance      = p.CurrentAppearance,
            InventoryItems  = BuildInventorySaveData(p.Inventory),
            TierReputation  = tm.GetTierReputations(),
            MissedRentDays  = pm.MissedRentDays,
            Skills          = new SkillsSaveData
            {
                Appraisal  = p.Skills.AppraisalSkill,
                Haggling   = p.Skills.HagglingSkill,
                Repair     = p.Skills.RepairSkill,
                Network    = p.Skills.NetworkSkill
            }
        };
    }

    private List<ItemSaveData> BuildInventorySaveData(Inventory inv)
    {
        var result = new List<ItemSaveData>();
        foreach (var item in inv.GetAllItems())
            result.Add(new ItemSaveData
            {
                ItemId         = item.ItemId,
                ItemTypeId     = item.Type?.ItemTypeId,
                Condition      = item.Condition,
                IsAuthentic    = item.IsAuthentic,
                PurchasedFor   = item.PurchasedFor,
                PurchasedFrom  = item.PurchasedFromMerchantId
            });
        return result;
    }

    private void ApplySaveData(SaveData data)
    {
        MarketClock.Instance.SetDay(data.CurrentDay);
        SocialTierManager.Instance.LoadTier(data.CurrentTier, data.HighestTier, data.TierReputation);
        Player.Instance.LoadFromSave(data);
        ProgressionManager.Instance.MissedRentDays = data.MissedRentDays;
    }
}

// ─────────────────────────────────────────────
//  Save data containers
// ─────────────────────────────────────────────
[Serializable]
public class SaveData
{
    public int              CurrentDay;
    public SocialTier       CurrentTier;
    public SocialTier       HighestTier;
    public float            Gold;
    public float            Prestige;
    public AppearanceTier   Appearance;
    public int              MissedRentDays;
    public float[]          TierReputation;

    public List<PrestigeEntry>  PrestigeHistory;
    public List<WalletEntry>    WalletHistory;
    public List<ItemSaveData>   InventoryItems;
    public SkillsSaveData       Skills;
}

[Serializable]
public class ItemSaveData
{
    public string         ItemId;
    public string         ItemTypeId;
    public ItemCondition  Condition;
    public bool           IsAuthentic;
    public float          PurchasedFor;
    public string         PurchasedFrom;
}

[Serializable]
public class SkillsSaveData
{
    public float Appraisal;
    public float Haggling;
    public float Repair;
    public float Network;
}
