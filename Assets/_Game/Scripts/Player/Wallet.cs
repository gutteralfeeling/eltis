using System;
using System.Collections.Generic;

// ─────────────────────────────────────────────
//  Wallet — player's gold
// ─────────────────────────────────────────────
[Serializable]
public class Wallet
{
    private const int MaxHistoryEntries = 50;

    public float Gold { get; private set; }

    private readonly List<WalletEntry> _history = new();

    public bool CanAfford(float amount) => Gold >= amount;

    public void Credit(float amount, string description = "")
    {
        Gold += amount;
        Record(amount, description);
    }

    public bool Debit(float amount, string description = "")
    {
        if (!CanAfford(amount)) return false;
        Gold -= amount;
        Record(-amount, description);
        return true;
    }

    public List<WalletEntry> GetHistory() => new(_history);

    public void LoadFromSave(float gold, List<WalletEntry> history)
    {
        Gold = gold;
        _history.Clear();
        if (history != null) _history.AddRange(history);
    }

    private void Record(float delta, string description)
    {
        _history.Add(new WalletEntry
        {
            Amount       = delta,
            Description  = description,
            BalanceAfter = Gold,
            Timestamp    = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        });
        while (_history.Count > MaxHistoryEntries) _history.RemoveAt(0);
    }
}

[Serializable]
public class WalletEntry
{
    public float  Amount;
    public string Description;
    public float  BalanceAfter;
    public long   Timestamp;
}
