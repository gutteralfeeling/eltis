using System;
using UnityEngine;

// ─────────────────────────────────────────────
//  GoalType enum
// ─────────────────────────────────────────────
public enum GoalType
{
    EarnGold,
    PayRent,
    PayDebt,
    AdvanceTier,
    CompleteTransactions,
    CatchFakes,
    BuildReputation,
    BuildPrestige,
    ObtainLicence,
    ResolveHurdle,
    MeetContact,
    RecoverFromFall   // Activated when a tier drop happens
}

// ─────────────────────────────────────────────
//  GoalReward
// ─────────────────────────────────────────────
[Serializable]
public class GoalReward
{
    public float      GoldBonus;
    public float      PrestigeBonus;
    public string     UnlockLicenceId;
    public string     UnlockToolId;
    public int        BonusInventorySlots;
    public bool       GrantsTierAccess;
    public SocialTier GrantedTier;
}

// ─────────────────────────────────────────────
//  Goal — one active objective
// ─────────────────────────────────────────────
[Serializable]
public class Goal
{
    public string     GoalId;
    public string     DisplayName;
    public string     Description;
    public GoalType   Type;
    public SocialTier TierContext;
    public float      TargetAmount;
    public float      CurrentAmount;
    public bool       IsCompleted      => CurrentAmount >= TargetAmount;
    public string     RewardDescription;
    public GoalReward Reward;

    public void Progress(float amount)
    {
        CurrentAmount = Mathf.Min(TargetAmount, CurrentAmount + amount);
    }

    // ── Built-in goal factories ───────────────

    public static Goal CreateFirstEarnings() => new Goal
    {
        GoalId            = "first_earnings",
        DisplayName       = "First Blood",
        Description       = "Earn 100 gold through trading.",
        Type              = GoalType.EarnGold,
        TierContext       = SocialTier.Slums,
        TargetAmount      = 100f,
        RewardDescription = "+20 prestige",
        Reward            = new GoalReward { PrestigeBonus = 20f }
    };

    public static Goal CreatePayRentGoal(float rentAmount) => new Goal
    {
        GoalId            = "pay_rent",
        DisplayName       = "Pay the Rent",
        Description       = $"Pay your rent of {rentAmount:F0}g before it's due.",
        Type              = GoalType.PayRent,
        TierContext       = SocialTierManager.Instance.CurrentTier,
        TargetAmount      = 1f,
        RewardDescription = "Stall secured for another cycle",
        Reward            = new GoalReward()
    };

    public static Goal CreateAdvanceTierGoal(SocialTier target) => new Goal
    {
        GoalId            = $"advance_to_{target}",
        DisplayName       = $"Rise to {SocialTierManager.Instance.GetConfig(target)?.DisplayName ?? target.ToString()}",
        Description       = "Meet all requirements and advance to the next tier.",
        Type              = GoalType.AdvanceTier,
        TierContext       = SocialTierManager.Instance.CurrentTier,
        TargetAmount      = 1f,
        RewardDescription = "Access to new markets and merchants",
        Reward            = new GoalReward { GrantsTierAccess = true, GrantedTier = target }
    };

    public static Goal CreateRecoveryGoal(SocialTier fellFrom) => new Goal
    {
        GoalId            = "recovery",
        DisplayName       = "Recover Your Standing",
        Description       = $"Rebuild after falling from {fellFrom}. Earn 200g and restore 50 prestige.",
        Type              = GoalType.RecoverFromFall,
        TierContext       = SocialTierManager.Instance.CurrentTier,
        TargetAmount      = 2f,   // 1 for gold target, 1 for prestige target
        RewardDescription = "Path back up",
        Reward            = new GoalReward { PrestigeBonus = 10f }
    };
}
