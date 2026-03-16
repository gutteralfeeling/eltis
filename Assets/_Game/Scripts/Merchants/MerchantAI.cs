using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  MerchantAI — decision-making for NPC merchant
// ─────────────────────────────────────────────
public class MerchantAI
{
    private readonly Merchant _merchant;

    public MerchantAI(Merchant merchant) => _merchant = merchant;

    /// <summary>Generate a counter-offer in response to a player offer.</summary>
    public Offer GenerateCounterOffer(Offer playerOffer, NegotiationSession session)
    {
        float playerGold = playerOffer.GoldOffered - playerOffer.GoldRequested;

        // Determine target price
        float targetPrice;
        if (playerOffer.Type == OfferType.BuyFromMerchant && playerOffer.ItemsRequested.Count > 0)
        {
            // Player is buying from merchant — merchant wants more
            float askingPrice = 0f;
            foreach (var item in playerOffer.ItemsRequested)
                askingPrice += _merchant.GetAskingPrice(item);

            // Move toward minimum accept each round
            float t = (float)session.RoundsElapsed / session.MaxRounds;
            float minAccept = 0f;
            foreach (var item in playerOffer.ItemsRequested)
                minAccept += _merchant.GetMinimumAcceptPrice(item);

            targetPrice = Mathf.Lerp(askingPrice, minAccept, t * GetPersonalityFlexibility());
        }
        else if (playerOffer.Type == OfferType.SellToMerchant && playerOffer.ItemsOffered.Count > 0)
        {
            // Player is selling to merchant — merchant offers less
            float maxPay = 0f;
            foreach (var item in playerOffer.ItemsOffered)
                maxPay += _merchant.GetMaximumPayPrice(item);

            float t = (float)session.RoundsElapsed / session.MaxRounds;
            targetPrice = Mathf.Lerp(maxPay * 0.7f, maxPay, t * GetPersonalityFlexibility());
        }
        else
        {
            // Complex trade — use simple gold valuation
            targetPrice = playerGold * (1f + (0.5f - GetPersonalityFlexibility()) * 0.3f);
        }

        // Keep the same item lists as the original offer — only the gold changes.
        // Complete() reads ItemsRequested for buys and ItemsOffered for sells,
        // so swapping them here would empty whichever list the transfer loop relies on.
        return new Offer
        {
            Type           = playerOffer.Type,
            ItemsOffered   = new List<Item>(playerOffer.ItemsOffered),
            ItemsRequested = new List<Item>(playerOffer.ItemsRequested),
            GoldOffered    = playerOffer.Type == OfferType.SellToMerchant ? targetPrice : 0f,
            GoldRequested  = playerOffer.Type == OfferType.BuyFromMerchant ? targetPrice : 0f,
            OffererId      = _merchant.Data.MerchantId,
            Timestamp      = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };
    }

    /// <summary>Returns true if the merchant accepts the player's offer.</summary>
    public bool EvaluateAcceptance(Offer offer, NegotiationSession session)
    {
        float repFactor = GetRelationshipFactor();

        if (offer.ItemsRequested.Count > 0 && offer.Type == OfferType.BuyFromMerchant)
        {
            float minimum = 0f;
            foreach (var item in offer.ItemsRequested)
                minimum += _merchant.GetMinimumAcceptPrice(item);

            // AutoBuyFrom puts the player's price in GoldRequested (amount player pays)
            return offer.GoldRequested >= minimum * repFactor;
        }

        if (offer.ItemsOffered.Count > 0 && offer.Type == OfferType.SellToMerchant)
        {
            float maximum = 0f;
            foreach (var item in offer.ItemsOffered)
                maximum += _merchant.GetMaximumPayPrice(item);

            // AutoSellTo puts the player's asking price in GoldOffered (amount merchant pays)
            return offer.GoldOffered <= maximum * repFactor;
        }

        return false;
    }

    /// <summary>
    /// Chance to generate a market tip from this merchant's knowledge.
    /// Returns null if no gossip generated this time.
    /// </summary>
    public Tip TryGenerateGossip(InformationNetwork intel)
    {
        if (intel == null) return null;
        if (Random.value > _merchant.Data.GossipChance) return null;

        var tier  = SocialTierManager.Instance?.CurrentTier ?? SocialTier.Slums;
        var items = _merchant.Stock.GetAllItems();
        if (items.Count == 0) return null;

        var item = items[Random.Range(0, items.Count)];

        // Secretive and Paranoid merchants rarely give accurate tips
        float accuracy = _merchant.Data.Personality == MerchantPersonality.Secretive ||
                         _merchant.Data.Personality == MerchantPersonality.Paranoid
            ? 0.4f : 0.75f;

        TipType type = _merchant.Stock.UsedSlots <= 2
            ? TipType.MerchantNeedsItem      // Running low → needs more
            : TipType.MerchantOversupplied;  // Well stocked → buying less

        string desc = type == TipType.MerchantNeedsItem
            ? $"{_merchant.Data.DisplayName} is running low on {item.Type?.DisplayName ?? "goods"} — good selling opportunity"
            : $"{_merchant.Data.DisplayName} is overstocked on {item.Type?.DisplayName ?? "goods"} — prices will drop";

        return Tip.Create(type, desc, tier,
            merchantId:  _merchant.Data.MerchantId,
            itemTypeId:  item.Type?.ItemTypeId,
            goldValue:   8f,
            accuracy:    accuracy,
            lifespanDays: 3);
    }

    /// <summary>Returns true if the merchant decides to walk away.</summary>
    public bool EvaluateWalkaway(NegotiationSession session)
    {
        // Walk away more likely if: many rounds elapsed, personality is stubborn/paranoid
        float walkChance = 0f;
        if (session.RoundsElapsed >= session.MaxRounds - 1)
            walkChance = 0.7f;
        else
            walkChance = session.RoundsElapsed * 0.05f + GetPersonalityWalkChance();

        return Random.value < walkChance;
    }

    private float GetPersonalityFlexibility() => _merchant.Data.Personality switch
    {
        MerchantPersonality.Stubborn   => 0.2f,
        MerchantPersonality.Desperate  => 0.9f,
        MerchantPersonality.Generous   => 0.8f,
        MerchantPersonality.Greedy     => 0.3f,
        MerchantPersonality.Cheerful   => 0.7f,
        MerchantPersonality.Paranoid   => 0.3f,
        MerchantPersonality.Scheming   => 0.5f,
        MerchantPersonality.Secretive  => 0.4f,
        _                              => 0.5f
    };

    private float GetPersonalityWalkChance() => _merchant.Data.Personality switch
    {
        MerchantPersonality.Stubborn  => 0.15f,
        MerchantPersonality.Paranoid  => 0.12f,
        _                             => 0.05f
    };

    private float GetRelationshipFactor()
    {
        // Combine transaction history with reputation system score
        float txScore  = _merchant.PlayerRelationshipScore;           // -100..100 from past deals
        float repScore = ReputationSystem.Instance != null
            ? ReputationSystem.Instance.GetReputation(_merchant.Data.MerchantId)
            : 0f;

        float combined = (txScore + repScore) * 0.5f;  // Average both signals

        // Rep > 50: 5% easier; Rep < -30: 10% harder
        if (combined > 50f)  return 0.95f;
        if (combined < -30f) return 1.10f;
        return 1f - (combined / 100f) * 0.1f;
    }
}
