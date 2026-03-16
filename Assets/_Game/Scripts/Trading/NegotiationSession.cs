using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  NegotiationState enum
// ─────────────────────────────────────────────
public enum NegotiationState
{
    Idle, PlayerOffering, WaitingForMerchant, MerchantCountered, Agreed, Cancelled
}

// ─────────────────────────────────────────────
//  NegotiationSession — manages one haggling sequence
// ─────────────────────────────────────────────
public class NegotiationSession
{
    public string           SessionId    { get; }
    public Merchant         Counterparty { get; }
    public NegotiationState State        { get; private set; }
    public int              RoundsElapsed { get; private set; }
    public int              MaxRounds    { get; }
    public List<Offer>      OfferHistory { get; } = new();
    public Offer            LastOffer    { get; private set; }

    private readonly MerchantAI _ai;

    public event Action<Offer>       OnMerchantCounterOffer;
    public event Action<Transaction> OnSessionComplete;
    public event Action              OnMerchantWalkedAway;

    public NegotiationSession(Merchant counterparty, int maxRounds = 5)
    {
        SessionId    = Guid.NewGuid().ToString("N").Substring(0, 8);
        Counterparty = counterparty;
        MaxRounds    = maxRounds;
        State        = NegotiationState.Idle;
        _ai          = new MerchantAI(counterparty);

        counterparty.IsInNegotiation = true;
        EventBus.Instance.Publish(new NegotiationStartedEvent { MerchantId = counterparty.Data.MerchantId });
    }

    public void PlayerMakesOffer(Offer offer)
    {
        if (State == NegotiationState.Cancelled || State == NegotiationState.Agreed) return;

        LastOffer = offer;
        OfferHistory.Add(offer);
        State = NegotiationState.WaitingForMerchant;
        RoundsElapsed++;

        MerchantResponds();
    }

    public void MerchantResponds()
    {
        if (_ai.EvaluateAcceptance(LastOffer, this))
        {
            // Merchant accepts
            Complete(LastOffer);
            return;
        }

        if (_ai.EvaluateWalkaway(this))
        {
            Cancel("Merchant walked away");
            OnMerchantWalkedAway?.Invoke();
            return;
        }

        // Counter offer
        var counter = _ai.GenerateCounterOffer(LastOffer, this);
        OfferHistory.Add(counter);
        LastOffer = counter;
        State     = NegotiationState.MerchantCountered;
        OnMerchantCounterOffer?.Invoke(counter);
    }

    public void PlayerAccepts()
    {
        if (LastOffer == null) return;
        Complete(LastOffer);
    }

    public void PlayerWalksAway() => Cancel("Player walked away");

    private void Complete(Offer agreedOffer)
    {
        State = NegotiationState.Agreed;
        Counterparty.IsInNegotiation = false;

        var player = Player.Instance;
        var tier   = SocialTierManager.Instance.CurrentTier;
        var economy = EconomyEngine.Instance;
        float profit = 0f;

        // Execute the exchange
        if (agreedOffer.Type == OfferType.BuyFromMerchant)
        {
            // Player pays gold, receives items
            if (!player.Wallet.Debit(agreedOffer.GoldRequested,
                $"Bought from {Counterparty.Data.DisplayName}")) { Cancel("Insufficient gold"); return; }

            foreach (var item in agreedOffer.ItemsRequested)
            {
                item.PurchasedFor            = agreedOffer.GoldRequested / Mathf.Max(1, agreedOffer.ItemsRequested.Count);
                item.PurchasedFromMerchantId = Counterparty.Data.MerchantId;
                player.Inventory.AddItem(item);
                Counterparty.Stock.RemoveItem(item);
                economy.RecordPurchase(item.Type?.ItemTypeId, tier, 1f);
            }

            profit = -agreedOffer.GoldRequested;  // Player spent gold
        }
        else if (agreedOffer.Type == OfferType.SellToMerchant)
        {
            // Player receives gold, gives items
            float totalItemValue = 0f;
            foreach (var item in agreedOffer.ItemsOffered)
            {
                totalItemValue += item.PurchasedFor;
                player.Inventory.RemoveItem(item);
                Counterparty.Stock.AddItem(item);
                economy.RecordSale(item.Type?.ItemTypeId, tier, 1f);
            }

            player.Wallet.Credit(agreedOffer.GoldOffered,
                $"Sold to {Counterparty.Data.DisplayName}");
            profit = agreedOffer.GoldOffered - totalItemValue;
        }

        // Build transaction record
        var items = agreedOffer.Type == OfferType.SellToMerchant
            ? agreedOffer.ItemsOffered : agreedOffer.ItemsRequested;

        var tx = new Transaction(
            buyerId:       agreedOffer.Type == OfferType.BuyFromMerchant ? "player" : Counterparty.Data.MerchantId,
            sellerId:      agreedOffer.Type == OfferType.SellToMerchant  ? "player" : Counterparty.Data.MerchantId,
            items:         items,
            goldExchanged: agreedOffer.Type == OfferType.BuyFromMerchant ? agreedOffer.GoldRequested : agreedOffer.GoldOffered,
            playerProfit:  profit,
            tier:          tier
        );

        Counterparty.RecordTransaction(tx);

        // Prestige for profitable trade
        if (profit > 20f)
            player.Prestige.Gain(profit * 0.005f, "Good deal");

        // Reputation — now backed by ReputationSystem
        string mid = Counterparty.Data.MerchantId;
        if (ReputationSystem.Instance != null)
        {
            if (profit >= 0)
                ReputationSystem.Instance.RecordFairDeal(mid);
            else if (profit < -10f)
                ReputationSystem.Instance.RecordUnfairDeal(mid);
        }

        // Merchant AI generates a tip from this deal
        var tip = new MerchantAI(Counterparty).TryGenerateGossip(InformationNetwork.Instance);
        if (tip != null) InformationNetwork.Instance?.AddTip(tip);

        // Skill XP
        player.Skills.GainHagglingXP(RoundsElapsed * 5f);

        EventBus.Instance.Publish(new TransactionCompletedEvent { Transaction = tx });
        OnSessionComplete?.Invoke(tx);
        EventBus.Instance.Publish(new NegotiationEndedEvent
            { MerchantId = Counterparty.Data.MerchantId, Agreed = true });

        Debug.Log($"[Negotiation] Complete. Profit: {profit:F0}g");
    }

    private void Cancel(string reason)
    {
        State = NegotiationState.Cancelled;
        Counterparty.IsInNegotiation = false;
        EventBus.Instance.Publish(new NegotiationEndedEvent
            { MerchantId = Counterparty.Data.MerchantId, Agreed = false });
        Debug.Log($"[Negotiation] Cancelled: {reason}");
    }
}
