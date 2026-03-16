using System;
using UnityEngine;

// ─────────────────────────────────────────────
//  PlayerSkills — four learnable skill tracks
// ─────────────────────────────────────────────
[Serializable]
public class PlayerSkills
{
    // Skill levels: each starts at 0 and grows via XP
    // Displayed as 0..100 for readability; internally unbounded float
    public float AppraisalSkill { get; private set; }
    public float HagglingSkill  { get; private set; }
    public float RepairSkill    { get; private set; }
    public float NetworkSkill   { get; private set; }

    private const float XpPerLevel = 100f;

    public void GainAppraisalXP(float amount) => AppraisalSkill = Mathf.Min(100f, AppraisalSkill + amount / XpPerLevel * 100f);
    public void GainHagglingXP(float amount)  => HagglingSkill  = Mathf.Min(100f, HagglingSkill  + amount / XpPerLevel * 100f);
    public void GainRepairXP(float amount)    => RepairSkill     = Mathf.Min(100f, RepairSkill    + amount / XpPerLevel * 100f);
    public void GainNetworkXP(float amount)   => NetworkSkill    = Mathf.Min(100f, NetworkSkill   + amount / XpPerLevel * 100f);

    /// <summary>
    /// Returns 0..1 probability of detecting a fake based on appraisal skill vs forgery quality.
    /// ForgeryQuality is 0..1 where 1 = perfect fake.
    /// </summary>
    public float GetFakeDetectionChance(float forgeryQuality)
    {
        float skillNorm = AppraisalSkill / 100f;
        // Base detection: skill vs forgery quality — higher skill beats better forgeries
        return Mathf.Clamp01(skillNorm - forgeryQuality + 0.5f);
    }

    public void LoadFromSave(float appraisal, float haggling, float repair, float network)
    {
        AppraisalSkill = appraisal;
        HagglingSkill  = haggling;
        RepairSkill    = repair;
        NetworkSkill   = network;
    }
}
