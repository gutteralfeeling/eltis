using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bootstraps all game singletons programmatically for the flat debug scene.
/// Attach to a single empty GameObject named "GameBootstrap" in the debug scene.
/// No prefabs or ScriptableObject assets required — everything is created at runtime.
/// </summary>
[DefaultExecutionOrder(-100)]
public class DebugBootstrap : MonoBehaviour
{
    [Header("Debug Settings")]
    public float StartingGold = 50f;
    public float DayDurationSeconds = 999f;  // Effectively disabled — days end manually

    // Created merchant references for easy access
    public List<Merchant> ActiveMerchants { get; private set; } = new();

    // Runtime ItemType proxies (no SO files needed)
    private ItemType _weaponType;
    private ItemType _gemType;
    private ItemType _clothType;

    void Awake()
    {
        CreateSingletons();
    }

    void Start()
    {
        ConfigureSystems();
        SpawnMerchants();
        StockMerchants();
        InitializeMerchantNetwork();
        Player.Instance.GiveStartingGold(StartingGold);
        Debug.Log("[DebugBootstrap] All systems online. Starting gold: " + StartingGold);
    }

    // ── Singleton creation ────────────────────────────────────────────────────

    private void CreateSingletons()
    {
        // Create in dependency order so Awake() runs correctly
        EnsureSingleton<EventBus>("EventBus");
        EnsureSingleton<MarketClock>("MarketClock");
        EnsureSingleton<EconomyEngine>("EconomyEngine");
        EnsureSingleton<ReputationSystem>("ReputationSystem");
        EnsureSingleton<InformationNetwork>("InformationNetwork");
        EnsureSingleton<SocialTierManager>("SocialTierManager");
        EnsureSingleton<Player>("Player");
        EnsureSingleton<ProgressionManager>("ProgressionManager");
        EnsureSingleton<SaveSystem>("SaveSystem");
        EnsureSingleton<GameManager>("GameManager");
    }

    private static T EnsureSingleton<T>(string goName) where T : MonoBehaviour
    {
        var existing = FindFirstObjectByType<T>();
        if (existing != null) return existing;
        var go = new GameObject(goName);
        DontDestroyOnLoad(go);
        return go.AddComponent<T>();
    }

    // ── System configuration ──────────────────────────────────────────────────

    private void ConfigureSystems()
    {
        // Clock: very long days so player controls endings manually
        MarketClock.Instance.DayDurationSeconds = DayDurationSeconds;

        // Build tier configs
        var configs = new TierConfig[]
        {
            TierConfig.CreateSlums(),
            TierConfig.CreateWorking(),
            TierConfig.CreateMerchantClass(),
            TierConfig.CreateNoble(),
            TierConfig.CreateShadow()
        };
        SocialTierManager.Instance.SetTierConfigs(configs);

        // Build item types
        _weaponType = MakeItemType("weapon_sword",   "Iron Sword",    ItemCategory.Weapon, 25f, SocialTier.Slums);
        _gemType    = MakeItemType("gem_ruby",        "Ruby",          ItemCategory.Gem,    80f, SocialTier.Working);
        _clothType  = MakeItemType("cloth_silk",      "Silk Bolt",     ItemCategory.Cloth,  40f, SocialTier.Slums);

        // Register base prices with economy engine
        EconomyEngine.Instance.SetBasePrice("weapon_sword", 25f);
        EconomyEngine.Instance.SetBasePrice("gem_ruby",     80f);
        EconomyEngine.Instance.SetBasePrice("cloth_silk",   40f);
    }

    private static ItemType MakeItemType(string id, string name, ItemCategory cat, float baseValue, SocialTier tier)
    {
        var t = ScriptableObject.CreateInstance<ItemType>();
        t.ItemTypeId    = id;
        t.DisplayName   = name;
        t.Category      = cat;
        t.BaseValue     = baseValue;
        t.NativeTier    = tier;
        return t;
    }

    // ── Merchant spawning ─────────────────────────────────────────────────────

    private void SpawnMerchants()
    {
        ActiveMerchants.Clear();
        ActiveMerchants.Add(SpawnMerchant("merchant_bram",  "Bram",  MerchantPersonality.Greedy,    SocialTier.Slums));
        ActiveMerchants.Add(SpawnMerchant("merchant_ada",   "Ada",   MerchantPersonality.Desperate, SocialTier.Slums));
        ActiveMerchants.Add(SpawnMerchant("merchant_ozwin", "Ozwin", MerchantPersonality.Stubborn,  SocialTier.Slums));

        // Rival merchant
        var rivalGo   = new GameObject("Merchant_Vex");
        var rival     = rivalGo.AddComponent<RivalMerchant>();
        var rivalData = MerchantData.CreateDefault("merchant_vex", "Vex", SocialTier.Slums, MerchantPersonality.Scheming);
        rivalData.IsRival = true;
        rival.Initialise(rivalData);
        rival.AggressivenessLevel = 0.6f;
        rival.WealthLevel         = 200f;
        ActiveMerchants.Add(rival);
    }

    private Merchant SpawnMerchant(string id, string name, MerchantPersonality personality, SocialTier tier)
    {
        var go   = new GameObject($"Merchant_{name}");
        var m    = go.AddComponent<Merchant>();
        var data = MerchantData.CreateDefault(id, name, tier, personality);
        m.Initialise(data);
        return m;
    }

    // ── Initial stock ─────────────────────────────────────────────────────────

    private void StockMerchants()
    {
        // Bram sells weapons
        ActiveMerchants[0].AddStock(_weaponType.CreateInstance(ItemCondition.Good));
        ActiveMerchants[0].AddStock(_weaponType.CreateInstance(ItemCondition.Fair));

        // Ada sells gems
        ActiveMerchants[1].AddStock(_gemType.CreateInstance(ItemCondition.Excellent));
        ActiveMerchants[1].AddStock(_gemType.CreateInstance(ItemCondition.Good));

        // Ozwin sells cloth
        ActiveMerchants[2].AddStock(_clothType.CreateInstance(ItemCondition.Good));
        ActiveMerchants[2].AddStock(_clothType.CreateInstance(ItemCondition.Poor));
    }

    // ── Merchant network setup ────────────────────────────────────────────────

    private void InitializeMerchantNetwork()
    {
        var rep = ReputationSystem.Instance;
        if (rep == null) return;

        // Register all merchants with their tier
        foreach (var m in ActiveMerchants)
            rep.RegisterMerchant(m.Data.MerchantId, m.Data.HomeTier);

        // Gossip network: Bram and Ada are rivals but know each other
        // Ozwin is neutral, knows both
        rep.AddGossipLink("merchant_bram",  "merchant_ozwin");
        rep.AddGossipLink("merchant_ada",   "merchant_ozwin");
        rep.AddGossipLink("merchant_bram",  "merchant_ada");
        // Vex is a loner — doesn't gossip
    }

    // ── Public helpers for simulator ─────────────────────────────────────────

    /// <summary>Restock all merchants with fresh random items.</summary>
    public void RestockAll()
    {
        var types = new[] { _weaponType, _gemType, _clothType };
        foreach (var m in ActiveMerchants)
        {
            // Clear existing stock
            foreach (var item in m.Stock.GetAllItems())
                m.Stock.RemoveItem(item);

            // Add 2 fresh items
            for (int i = 0; i < 2; i++)
            {
                var type = types[Random.Range(0, types.Length)];
                var cond = (ItemCondition)Random.Range(2, 6);  // Fair..Pristine
                m.AddStock(type.CreateInstance(cond));
            }

            m.RefreshDailyStock(SocialTierManager.Instance.CurrentTier);
        }
    }

    public RivalMerchant GetRival() =>
        ActiveMerchants.Find(m => m is RivalMerchant) as RivalMerchant;

    /// <summary>Give the player a licence for a given category.</summary>
    public void GivePlayerLicence(string id, string name, ItemCategory category)
    {
        var licence = GuildLicence.Create(id, name, category, 0f); // Free in debug
        licence.IsActive = true;
        licence.PurchasedOnDay = MarketClock.Instance.CurrentDay;
        Player.Instance.TryPurchaseLicence(new GuildLicence
        {
            LicenceId   = id,
            DisplayName = name,
            Category    = category,
            PurchaseCost = 0f,
            IsActive    = false
        });
    }
}
