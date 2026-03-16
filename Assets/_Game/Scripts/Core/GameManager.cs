using UnityEngine;

// ─────────────────────────────────────────────
//  GameManager — central coordinator
// ─────────────────────────────────────────────
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public EconomyEngine        Economy     { get; private set; }
    public ProgressionManager   Progression { get; private set; }
    public SocialTierManager    TierManager { get; private set; }
    public MarketClock          Clock       { get; private set; }
    public SaveSystem           Save        { get; private set; }
    public InformationNetwork   Intel       { get; private set; }

    public GameState CurrentState { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        Economy     = EconomyEngine.Instance;
        Progression = ProgressionManager.Instance;
        TierManager = SocialTierManager.Instance;
        Clock       = MarketClock.Instance;
        Save        = SaveSystem.Instance;
        Intel       = InformationNetwork.Instance;

        ChangeState(GameState.MarketOpen);
        StartNewDay();
    }

    public void ChangeState(GameState newState)
    {
        CurrentState = newState;
        Debug.Log($"[GameManager] State → {newState}");
    }

    public void StartNewDay()
    {
        ChangeState(GameState.MarketOpen);
        Clock.OpenMarket();

        // Refresh all merchants for the new day
        var merchants = FindObjectsByType<Merchant>(FindObjectsSortMode.None);
        foreach (var m in merchants)
            m.RefreshDailyStock(TierManager.CurrentTier);

        Debug.Log($"[GameManager] Day {Clock.CurrentDay} started.");
    }

    public void EndMarketDay()
    {
        ChangeState(GameState.MarketClosed);

        var goldBefore = Player.Instance.Wallet.Gold;

        Progression.AdvanceDay();

        var goldEarned = Player.Instance.Wallet.Gold - goldBefore;
        EventBus.Instance.Publish(new DayEndedEvent
        {
            Day       = Clock.CurrentDay,
            GoldEarned = goldEarned
        });

        // Decay economy pressure
        Economy.DecayPressure(1f);

        // Hurdle evaluation
        TierManager.EvaluateDailyHurdles();

        // Reputation decay
        ReputationSystem.Instance?.AdvanceDay();

        // Age intel tips
        Intel?.AgeTips(1);

        // Rivals compete for stock before new day opens
        var rivals = FindObjectsByType<RivalMerchant>(FindObjectsSortMode.None);
        var allMerchants = new System.Collections.Generic.List<Merchant>(
            FindObjectsByType<Merchant>(FindObjectsSortMode.None));
        foreach (var rival in rivals)
            rival.EvaluateMarket(allMerchants);

        // Chance player overhears free gossip
        Intel?.OverhearGossip(TierManager.CurrentTier);

        // Goal check
        Progression.CheckGoalCompletion();

        // Auto-save
        Save.SaveGame();

        // Start next day
        Clock.AdvanceDay();
        StartNewDay();
    }
}

public enum GameState
{
    MainMenu,
    MarketOpen,
    MarketClosed,
    Negotiating,
    Inspecting,
    TierEvent,
    Paused
}
