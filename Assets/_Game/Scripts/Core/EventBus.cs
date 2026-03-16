using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  EventBus — decoupled publish / subscribe
// ─────────────────────────────────────────────
public class EventBus : MonoBehaviour
{
    public static EventBus Instance { get; private set; }

    private readonly Dictionary<Type, List<Delegate>> _handlers = new();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void Subscribe<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        if (!_handlers.ContainsKey(type)) _handlers[type] = new List<Delegate>();
        _handlers[type].Add(handler);
    }

    public void Unsubscribe<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        if (_handlers.TryGetValue(type, out var list)) list.Remove(handler);
    }

    public void Publish<T>(T eventData) where T : struct
    {
        var type = typeof(T);
        if (!_handlers.TryGetValue(type, out var list)) return;
        // Iterate copy in case handlers modify subscription
        var copy = new List<Delegate>(list);
        foreach (var d in copy)
            (d as Action<T>)?.Invoke(eventData);
    }
}

// ─────────────────────────────────────────────
//  Event structs
// ─────────────────────────────────────────────
public struct TransactionCompletedEvent  { public Transaction Transaction; }
public struct ReputationChangedEvent     { public string MerchantId; public float Delta; }
public struct DayEndedEvent              { public int Day; public float GoldEarned; }
public struct TierUnlockedEvent          { public SocialTier NewTier; }
public struct TierHurdleTriggeredEvent   { public TierHurdle Hurdle; }
public struct TierFallbackEvent          { public SocialTier FellTo; public string Reason; }
public struct RentDueEvent               { public float Amount; public int DaysRemaining; }
public struct RentFailedEvent            { public SocialTier CurrentTier; }
public struct PrestigeChangedEvent       { public float Delta; public float NewTotal; }
public struct NegotiationStartedEvent    { public string MerchantId; }
public struct NegotiationEndedEvent      { public string MerchantId; public bool Agreed; }
public struct RivalGrabbedDealEvent      { public string RivalId; public Item Item; }
public struct GossipReceivedEvent        { public Tip Tip; }
public struct MarketEventStartedEvent    { public MarketEvent Event; }
public struct MarketEventEndedEvent      { public string EventId; }
