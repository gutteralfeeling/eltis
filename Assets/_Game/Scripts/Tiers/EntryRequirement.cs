using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────
//  EntryRequirement — conditions to enter a tier
// ─────────────────────────────────────────────
[Serializable]
public class EntryRequirement
{
    public float        GoldThreshold;
    public float        PrestigeThreshold;
    public float        ReputationThreshold;    // In CURRENT tier district
    public int          RequiredGuildLicences;
    public bool         RequiresVoucher;
    public bool         RequiresQuestCompletion;
    public string       RequiredQuestId;
    public List<string> RequiredLicenceIds;
    public bool         RequiresInvitation;
    public AppearanceTier MinAppearance;
}

// ─────────────────────────────────────────────
//  EntryRequirementResult — check outcome
// ─────────────────────────────────────────────
public class EntryRequirementResult
{
    public bool          IsEligible;
    public List<string>  UnmetConditions = new();
}
