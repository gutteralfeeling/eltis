using System;

// ─────────────────────────────────────────────
//  GuildLicence — permission to trade a category
// ─────────────────────────────────────────────
[Serializable]
public class GuildLicence
{
    public string       LicenceId;
    public string       DisplayName;
    public ItemCategory Category;
    public float        PurchaseCost;
    public float        RenewalCostPerDay;
    public int          PurchasedOnDay;
    public bool         IsActive;

    // Convenience factory
    public static GuildLicence Create(string id, string name, ItemCategory cat,
                                      float cost, float renewalPerDay = 0f)
        => new GuildLicence
        {
            LicenceId        = id,
            DisplayName      = name,
            Category         = cat,
            PurchaseCost     = cost,
            RenewalCostPerDay = renewalPerDay,
            IsActive         = false
        };
}
