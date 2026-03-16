using UnityEngine;

// ─────────────────────────────────────────────
//  MarketClock — tracks in-game time per day
// ─────────────────────────────────────────────
public class MarketClock : MonoBehaviour
{
    public static MarketClock Instance { get; private set; }

    [Tooltip("Real-time seconds for one full market day (set low for debug)")]
    public float DayDurationSeconds = 1200f;

    public float CurrentTime     { get; private set; }   // 0..1 normalised
    public int   CurrentDay      { get; private set; }
    public bool  IsMarketOpen    { get; private set; }
    public float TimeRemaining   => DayDurationSeconds * (1f - CurrentTime);

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (!IsMarketOpen) return;
        Tick(Time.deltaTime);
    }

    public void OpenMarket()
    {
        IsMarketOpen = true;
        CurrentTime  = 0f;
    }

    public void CloseMarket()
    {
        IsMarketOpen = false;
        CurrentTime  = 1f;
        GameManager.Instance?.EndMarketDay();
    }

    /// <summary>Advance time manually (used by debug fast-forward).</summary>
    public void Tick(float deltaTime)
    {
        if (!IsMarketOpen) return;
        CurrentTime += deltaTime / DayDurationSeconds;
        if (CurrentTime >= 1f) CloseMarket();
    }

    /// <summary>Immediately close the market (debug shortcut).</summary>
    public void ForceEndDay()
    {
        if (IsMarketOpen) CloseMarket();
    }

    public void SetDay(int day) => CurrentDay = day;
    public void AdvanceDay()    => CurrentDay++;
}
