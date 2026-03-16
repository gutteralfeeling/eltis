using UnityEngine;

// ─────────────────────────────────────────────
//  TierHurdle — runtime active hurdle instance
// ─────────────────────────────────────────────
public class TierHurdle
{
    public TierHurdleConfig Config       { get; }
    public HurdleState      State        { get; private set; }
    public int              DayTriggered { get; }
    public int              DeadlineDay  { get; }   // Resolve by this day or consequences apply
    public float            GoldDemanded { get; }   // Calculated at creation time

    public TierHurdle(TierHurdleConfig config, int dayTriggered, int deadlineDays = 3)
    {
        Config       = config;
        State        = HurdleState.Active;
        DayTriggered = dayTriggered;
        DeadlineDay  = dayTriggered + deadlineDays;
        GoldDemanded = config.ResolutionGoldCost;
    }

    public bool IsActive   => State == HurdleState.Active;
    public bool IsExpired(int currentDay) => IsActive && currentDay > DeadlineDay;

    // ── Resolution options ────────────────────

    /// <summary>Player pays/completes the resolution. Returns true if player could afford it.</summary>
    public bool Resolve(string resolutionOptionId = "pay")
    {
        if (!IsActive) return false;

        // Deduct gold if required
        if (GoldDemanded > 0f)
        {
            if (!Player.Instance.Wallet.Debit(GoldDemanded, $"Hurdle resolved: {Config.DisplayName}"))
                return false;   // Can't afford
        }

        State = HurdleState.Resolved;
        Debug.Log($"[TierHurdle] Resolved: {Config.DisplayName}");
        // Small prestige gain for handling it
        Player.Instance.Prestige.Gain(2f, $"Handled: {Config.DisplayName}");
        return true;
    }

    /// <summary>Hurdle explicitly failed by player action or event.</summary>
    public void Fail()
    {
        if (!IsActive) return;
        State = HurdleState.Failed;
        ApplyConsequences("failed");
    }

    /// <summary>Player ignored the hurdle past its deadline — full consequences.</summary>
    public void Ignore()
    {
        if (!IsActive) return;
        State = HurdleState.Ignored;
        ApplyConsequences("ignored");
    }

    private void ApplyConsequences(string reason)
    {
        var p  = Player.Instance;
        var tm = SocialTierManager.Instance;

        // Gold penalty
        if (Config.GoldConsequence > 0f)
            p.Wallet.Debit(Mathf.Min(Config.GoldConsequence, p.Wallet.Gold),
                           $"Hurdle {reason}: {Config.DisplayName}");

        // Prestige penalty
        if (Config.PrestigeConsequence > 0f)
            p.Prestige.Lose(Config.PrestigeConsequence, $"Hurdle {reason}: {Config.DisplayName}");

        // Tier drop
        if (Config.CanCauseTierDrop)
        {
            var dropTo = (SocialTier)Mathf.Max(0, (int)tm.CurrentTier - 1);
            tm.ForceTierDrop(dropTo, $"Hurdle {reason}: {Config.DisplayName}");
        }

        Debug.Log($"[TierHurdle] Consequences applied for {Config.DisplayName} ({reason})");
    }
}
