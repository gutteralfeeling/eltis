using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  ProgressionManager — day loop, rent, goals
// ─────────────────────────────────────────────
public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance { get; private set; }

    public Goal         ActiveGoal      { get; private set; }
    public List<Goal>   CompletedGoals  { get; } = new();

    // Rent tracking
    public int   MissedRentDays { get; set; }
    private float _goldAtDayStart;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // Subscribe to events that feed goal progress
        EventBus.Instance.Subscribe<TransactionCompletedEvent>(OnTransaction);
        EventBus.Instance.Subscribe<TierUnlockedEvent>(OnTierUnlocked);
        EventBus.Instance.Subscribe<TierFallbackEvent>(OnTierFell);
        EventBus.Instance.Subscribe<PrestigeChangedEvent>(OnPrestigeChanged);

        // Initial goal
        ActiveGoal = Goal.CreateFirstEarnings();
    }

    void OnDestroy()
    {
        if (EventBus.Instance == null) return;
        EventBus.Instance.Unsubscribe<TransactionCompletedEvent>(OnTransaction);
        EventBus.Instance.Unsubscribe<TierUnlockedEvent>(OnTierUnlocked);
        EventBus.Instance.Unsubscribe<TierFallbackEvent>(OnTierFell);
        EventBus.Instance.Unsubscribe<PrestigeChangedEvent>(OnPrestigeChanged);
    }

    // ── Day cycle ────────────────────────────────

    public void AdvanceDay()
    {
        _goldAtDayStart = Player.Instance.Wallet.Gold;
        TryPayRent();
    }

    // ── Rent ─────────────────────────────────────

    public float GetCurrentRentAmount()
    {
        var config = SocialTierManager.Instance.CurrentConfig;
        return config?.RentPerDay ?? 5f;
    }

    public int DaysUntilRentDue()
    {
        // Rent due every 7 days in Slums, every 5 in Working, every 3 in higher tiers
        var tier = SocialTierManager.Instance.CurrentTier;
        int cycle = tier switch
        {
            SocialTier.Slums         => 7,
            SocialTier.Working       => 5,
            SocialTier.MerchantClass => 3,
            _                        => 2
        };
        return cycle - (MarketClock.Instance.CurrentDay % cycle);
    }

    public bool TryPayRent()
    {
        float rent = GetCurrentRentAmount();
        bool paid  = Player.Instance.Wallet.Debit(rent, "Rent");

        if (paid)
        {
            MissedRentDays = 0;
            Debug.Log($"[Progression] Rent paid: {rent}g");

            // Feed PayRent goal
            if (ActiveGoal?.Type == GoalType.PayRent)
                ActiveGoal.Progress(1f);
        }
        else
        {
            MissedRentDays++;
            Debug.LogWarning($"[Progression] Rent failed! Missed days: {MissedRentDays}");

            var config = SocialTierManager.Instance.CurrentConfig;
            int gracePeriod = config?.RentGracePeriodDays ?? 3;

            EventBus.Instance.Publish(new RentDueEvent
            {
                Amount        = rent,
                DaysRemaining = Mathf.Max(0, gracePeriod - MissedRentDays)
            });

            if (MissedRentDays > gracePeriod)
            {
                EventBus.Instance.Publish(new RentFailedEvent
                    { CurrentTier = SocialTierManager.Instance.CurrentTier });

                var dropTo = (SocialTier)Mathf.Max(0, (int)SocialTierManager.Instance.CurrentTier - 1);
                SocialTierManager.Instance.ForceTierDrop(dropTo,
                    $"Failed to pay rent for {MissedRentDays} days");

                MissedRentDays = 0;
            }
        }

        return paid;
    }

    // ── Goal tracking ────────────────────────────

    public void CheckGoalCompletion()
    {
        if (ActiveGoal == null) return;
        if (!ActiveGoal.IsCompleted) return;

        Debug.Log($"[Progression] Goal completed: {ActiveGoal.DisplayName}");
        CompletedGoals.Add(ActiveGoal);

        // Apply reward
        var reward = ActiveGoal.Reward;
        if (reward != null)
        {
            if (reward.GoldBonus > 0)
                Player.Instance.Wallet.Credit(reward.GoldBonus, $"Goal reward: {ActiveGoal.DisplayName}");
            if (reward.PrestigeBonus > 0)
                Player.Instance.Prestige.Gain(reward.PrestigeBonus, $"Goal reward: {ActiveGoal.DisplayName}");
            if (reward.BonusInventorySlots > 0)
                Player.Instance.Inventory.ExpandSlots(reward.BonusInventorySlots);
        }

        SetNextGoal();
    }

    private void SetNextGoal()
    {
        var tier = SocialTierManager.Instance.CurrentTier;
        var nextTier = (SocialTier)Mathf.Min((int)SocialTier.Shadow, (int)tier + 1);

        // Rotate through meaningful goals
        int completedCount = CompletedGoals.Count;
        ActiveGoal = (completedCount % 3) switch
        {
            0 => Goal.CreateAdvanceTierGoal(nextTier),
            1 => Goal.CreatePayRentGoal(GetCurrentRentAmount()),
            _ => Goal.CreateFirstEarnings()
        };
        Debug.Log($"[Progression] New goal: {ActiveGoal.DisplayName}");
    }

    // ── Event handlers ───────────────────────────

    private void OnTransaction(TransactionCompletedEvent e)
    {
        if (ActiveGoal == null) return;
        if (ActiveGoal.Type == GoalType.EarnGold && e.Transaction.PlayerProfit > 0)
            ActiveGoal.Progress(e.Transaction.PlayerProfit);
        if (ActiveGoal.Type == GoalType.CompleteTransactions)
            ActiveGoal.Progress(1f);
    }

    private void OnTierUnlocked(TierUnlockedEvent e)
    {
        if (ActiveGoal?.Type == GoalType.AdvanceTier)
            ActiveGoal.Progress(1f);
    }

    private void OnTierFell(TierFallbackEvent e)
    {
        ActiveGoal = Goal.CreateRecoveryGoal(SocialTierManager.Instance.CurrentTier);
        MissedRentDays = 0;
    }

    private void OnPrestigeChanged(PrestigeChangedEvent e)
    {
        if (ActiveGoal?.Type == GoalType.BuildPrestige && e.Delta > 0)
            ActiveGoal.Progress(e.Delta);
        if (ActiveGoal?.Type == GoalType.RecoverFromFall && e.Delta > 0)
            ActiveGoal.Progress(e.Delta / 50f);  // 50 prestige = 1 unit of progress
    }
}
