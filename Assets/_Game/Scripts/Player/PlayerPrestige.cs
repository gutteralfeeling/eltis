using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  PlayerPrestige — social standing, 0..1000
// ─────────────────────────────────────────────
[Serializable]
public class PlayerPrestige
{
    private const int MaxHistory = 50;

    public float Score { get; private set; }

    public PrestigeRank Rank => GetRank();

    private readonly List<PrestigeEntry> _history = new();

    public void Gain(float amount, string reason)
    {
        Score = Mathf.Min(1000f, Score + amount);
        Record(amount, reason);
        EventBus.Instance?.Publish(new PrestigeChangedEvent { Delta = amount, NewTotal = Score });
    }

    public void Lose(float amount, string reason)
    {
        Score = Mathf.Max(0f, Score - amount);
        Record(-amount, reason);
        EventBus.Instance?.Publish(new PrestigeChangedEvent { Delta = -amount, NewTotal = Score });
    }

    public List<PrestigeEntry> GetHistory() => new(_history);

    public void LoadFromSave(float score, List<PrestigeEntry> history)
    {
        Score = score;
        _history.Clear();
        if (history != null) _history.AddRange(history);
    }

    private PrestigeRank GetRank()
    {
        if (Score < 100)  return PrestigeRank.Unknown;
        if (Score < 300)  return PrestigeRank.Recognised;
        if (Score < 500)  return PrestigeRank.Respected;
        if (Score < 700)  return PrestigeRank.Established;
        if (Score < 900)  return PrestigeRank.Influential;
        return PrestigeRank.Legendary;
    }

    private void Record(float delta, string reason)
    {
        _history.Add(new PrestigeEntry
        {
            Delta      = delta,
            Reason     = reason,
            ScoreAfter = Score,
            DayNumber  = MarketClock.Instance != null ? MarketClock.Instance.CurrentDay : 0
        });
        while (_history.Count > MaxHistory) _history.RemoveAt(0);
    }
}

public enum PrestigeRank
{
    Unknown,       // 0–99
    Recognised,    // 100–299
    Respected,     // 300–499
    Established,   // 500–699
    Influential,   // 700–899
    Legendary      // 900–1000
}

[Serializable]
public class PrestigeEntry
{
    public float  Delta;
    public string Reason;
    public float  ScoreAfter;
    public int    DayNumber;
}
