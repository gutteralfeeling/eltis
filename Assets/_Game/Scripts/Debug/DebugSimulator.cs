using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Flat/desktop debug UI. Attach to the same GameObject as DebugBootstrap.
/// Renders everything via OnGUI — no Canvas or scene setup required.
/// Use the buttons to simulate market days, trigger deals, and stress-test tier logic.
/// </summary>
[RequireComponent(typeof(DebugBootstrap))]
public class DebugSimulator : MonoBehaviour
{
    // ── Layout (computed each frame from screen size) ─────────────────────────
    private const float Padding  = 6f;
    private const float BtnH     = 26f;
    private const float LabelH   = 20f;

    // ── State ─────────────────────────────────────────────────────────────────
    private DebugBootstrap _boot;
    private Vector2        _logScroll;
    private Vector2        _merchantScroll;
    private Vector2        _hurdleScroll;
    private Vector2        _leftColScroll;
    private Vector2        _midColScroll;
    private Vector2        _reputationScroll;
    private Vector2        _intelScroll;
    private readonly List<string> _eventLog = new();

    private int    _fastForwardDays = 5;
    private int    _selectedMerchant;
    private string _lastError = "";

    // GUI skin colours
    private GUIStyle _headerStyle;
    private GUIStyle _subStyle;
    private GUIStyle _errorStyle;
    private bool     _stylesInitialised;

    void Awake()
    {
        _boot = GetComponent<DebugBootstrap>();
    }

    void Start()
    {
        // Log tier events
        EventBus.Instance.Subscribe<TierUnlockedEvent>(e => Log($"[TIER UP] → {e.NewTier}"));
        EventBus.Instance.Subscribe<TierFallbackEvent>(e => Log($"[TIER DROP] → {e.FellTo} ({e.Reason})"));
        EventBus.Instance.Subscribe<TierHurdleTriggeredEvent>(e => Log($"[HURDLE] {e.Hurdle.Config.DisplayName}"));
        EventBus.Instance.Subscribe<RentDueEvent>(e => Log($"[RENT DUE] {e.Amount:F0}g — {e.DaysRemaining}d left"));
        EventBus.Instance.Subscribe<RentFailedEvent>(e => Log($"[RENT FAILED] at {e.CurrentTier}"));
        EventBus.Instance.Subscribe<TransactionCompletedEvent>(e =>
            Log($"[DEAL] profit {e.Transaction.PlayerProfit:+0.#;-0.#}g on day {e.Transaction.DayNumber}"));
        EventBus.Instance.Subscribe<PrestigeChangedEvent>(e =>
            Log($"[PRESTIGE] {e.Delta:+0.#;-0.#} → {e.NewTotal:F0}"));
        EventBus.Instance.Subscribe<ReputationChangedEvent>(e =>
            Log($"[REP] {e.MerchantId} {e.Delta:+0.#;-0.#} → {ReputationSystem.Instance?.GetReputation(e.MerchantId):F0}"));
        EventBus.Instance.Subscribe<RivalGrabbedDealEvent>(e =>
            Log($"[RIVAL] Vex grabbed {e.Item?.Type?.DisplayName ?? "item"} before you"));
        EventBus.Instance.Subscribe<MarketEventStartedEvent>(e =>
            Log($"[MARKET EVENT] {e.Event.DisplayName} started ({e.Event.DurationDays} days)"));
        EventBus.Instance.Subscribe<MarketEventEndedEvent>(e =>
            Log($"[MARKET EVENT] {e.EventId} ended"));
    }

    // ── OnGUI ─────────────────────────────────────────────────────────────────

    void OnGUI()
    {
        EnsureStyles();

        float sw = Screen.width;
        float sh = Screen.height;

        // Divide screen into three equal columns, regardless of resolution
        float colW = (sw - Padding * 4) / 3f;
        float colH = sh - Padding * 2;

        float x0 = Padding;
        float x1 = x0 + colW + Padding;
        float x2 = x1 + colW + Padding;

        // ── Left: Status + Hurdles ────────────────────────────────────────────
        GUILayout.BeginArea(new Rect(x0, Padding, colW, colH));
        _leftColScroll = GUILayout.BeginScrollView(_leftColScroll);
        DrawStatusPanel();
        GUILayout.Space(6);
        DrawHurdlePanel();
        GUILayout.Space(6);
        DrawReputationPanel();
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // ── Middle: Controls + Merchants ─────────────────────────────────────
        GUILayout.BeginArea(new Rect(x1, Padding, colW, colH));
        _midColScroll = GUILayout.BeginScrollView(_midColScroll);
        DrawControlPanel();
        GUILayout.Space(6);
        DrawMerchantPanel();
        GUILayout.Space(6);
        DrawMarketEventsPanel();
        GUILayout.Space(6);
        DrawIntelPanel();
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // ── Right: Event Log ──────────────────────────────────────────────────
        GUILayout.BeginArea(new Rect(x2, Padding, colW, colH));
        DrawLogPanel(colH);
        GUILayout.EndArea();
    }

    // ── Status panel (left top) ───────────────────────────────────────────────
    private void DrawStatusPanel()
    {
        if (!IsReady()) return;
        var p  = Player.Instance;
        var tm = SocialTierManager.Instance;
        var pm = ProgressionManager.Instance;
        var cl = MarketClock.Instance;

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("── PLAYER STATUS ──", _headerStyle);
        GUILayout.Label($"Day:           {cl.CurrentDay}");
        GUILayout.Label($"Tier:          {tm.CurrentTier}  ({tm.CurrentConfig?.DisplayName ?? "-"})");
        GUILayout.Label($"Highest:       {tm.HighestReached}");
        GUILayout.Label($"Gold:          {p.Wallet.Gold:F1}g");
        GUILayout.Label($"Prestige:      {p.Prestige.Score:F0}  [{p.Prestige.Rank}]");
        GUILayout.Label($"Appearance:    {p.CurrentAppearance}");
        GUILayout.Label($"Licences:      {p.ActiveLicenceCount}");
        GUILayout.Label($"Inventory:     {p.Inventory.UsedSlots}/{p.Inventory.MaxSlots} slots");
        GUILayout.Label($"Missed Rent:   {pm.MissedRentDays} day(s)");
        GUILayout.Label($"Rent/day:      {pm.GetCurrentRentAmount():F0}g");
        GUILayout.Label($"Due in:        {pm.DaysUntilRentDue()} day(s)");
        GUILayout.Space(4);
        GUILayout.Label("── TIER REPUTATION ──", _subStyle);
        for (int i = 0; i <= (int)SocialTier.Shadow; i++)
        {
            var t = (SocialTier)i;
            GUILayout.Label($"  {t,-16} {tm.GetTierReputation(t):F0}");
        }
        GUILayout.Space(4);
        if (pm.ActiveGoal != null)
        {
            GUILayout.Label("── ACTIVE GOAL ──", _subStyle);
            GUILayout.Label($"  {pm.ActiveGoal.DisplayName}");
            GUILayout.Label($"  {pm.ActiveGoal.CurrentAmount:F0}/{pm.ActiveGoal.TargetAmount:F0}");
        }
        GUILayout.EndVertical();
    }

    // ── Hurdle panel (left bottom) ────────────────────────────────────────────
    private void DrawHurdlePanel()
    {
        if (!IsReady()) return;
        var hurdles = SocialTierManager.Instance.GetActiveHurdles();

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label($"── ACTIVE HURDLES ({hurdles.Count}) ──", _headerStyle);

        _hurdleScroll = GUILayout.BeginScrollView(_hurdleScroll, GUILayout.Height(150));
        if (hurdles.Count == 0)
        {
            GUILayout.Label("  (none)");
        }
        else
        {
            foreach (var h in hurdles)
            {
                GUILayout.Label($"⚠ {h.Config.DisplayName}  [deadline day {h.DeadlineDay}]");
                GUILayout.Label($"  Cost to resolve: {h.GoldDemanded:F0}g", _subStyle);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Resolve", GUILayout.Height(22)))
                {
                    bool ok = h.Resolve();
                    Log(ok ? $"[HURDLE RESOLVED] {h.Config.DisplayName}" : "[HURDLE RESOLVE FAILED] Not enough gold");
                }
                if (GUILayout.Button("Fail", GUILayout.Height(22)))
                {
                    h.Fail();
                    Log($"[HURDLE FAILED] {h.Config.DisplayName}");
                }
                if (GUILayout.Button("Ignore", GUILayout.Height(22)))
                {
                    h.Ignore();
                    Log($"[HURDLE IGNORED] {h.Config.DisplayName}");
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();
    }

    // ── Control panel (middle top) ────────────────────────────────────────────
    private void DrawControlPanel()
    {
        if (!IsReady()) return;

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("── DAY CONTROLS ──", _headerStyle);

        if (GUILayout.Button("End Day (advance 1)", GUILayout.Height(BtnH)))
            SimulateEndDay(1);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button($"Fast Forward ×{_fastForwardDays}", GUILayout.Height(BtnH)))
            SimulateEndDay(_fastForwardDays);
        _fastForwardDays = (int)GUILayout.HorizontalSlider(_fastForwardDays, 1, 30, GUILayout.Width(100));
        GUILayout.Label($"{_fastForwardDays}d", GUILayout.Width(28));
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUILayout.Label("── TIER CONTROLS ──", _headerStyle);

        if (GUILayout.Button("Try Advance Tier", GUILayout.Height(BtnH)))
        {
            bool ok = SocialTierManager.Instance.TryAdvanceTier();
            if (!ok)
            {
                var next = (SocialTier)((int)SocialTierManager.Instance.CurrentTier + 1);
                var result = SocialTierManager.Instance.CheckEntryRequirements(next);
                _lastError = "Can't advance: " + string.Join(", ", result.UnmetConditions);
                Log("[ADVANCE BLOCKED] " + _lastError);
            }
        }

        if (GUILayout.Button("Force Tier Drop ↓", GUILayout.Height(BtnH)))
        {
            var dropTo = (SocialTier)Mathf.Max(0, (int)SocialTierManager.Instance.CurrentTier - 1);
            SocialTierManager.Instance.ForceTierDrop(dropTo, "Debug forced drop");
        }

        GUILayout.Space(6);
        GUILayout.Label("── CHEAT TOOLS ──", _headerStyle);

        if (GUILayout.Button("Give 500g", GUILayout.Height(BtnH)))
        {
            Player.Instance.Wallet.Credit(500f, "Debug cheat");
            Log("[CHEAT] +500g");
        }
        if (GUILayout.Button("Give 50 Prestige", GUILayout.Height(BtnH)))
        {
            Player.Instance.Prestige.Gain(50f, "Debug cheat");
            Log("[CHEAT] +50 prestige");
        }
        if (GUILayout.Button("Set Tier Rep +40", GUILayout.Height(BtnH)))
        {
            var tier = SocialTierManager.Instance.CurrentTier;
            foreach (var m in _boot.ActiveMerchants)
                if (m.Data.HomeTier == tier)
                    ReputationSystem.Instance?.RecordFairDeal(m.Data.MerchantId, 40f);
            Log($"[CHEAT] +40 rep with all {tier} merchants");
        }
        if (GUILayout.Button("Buy Appearance Upgrade", GUILayout.Height(BtnH)))
        {
            var next = (AppearanceTier)Mathf.Min(4, (int)Player.Instance.CurrentAppearance + 1);
            // Give free gold first to cover cost in debug
            Player.Instance.Wallet.Credit(9999f, "Debug temp gold");
            bool ok = Player.Instance.UpgradeAppearance(next);
            Player.Instance.Wallet.Debit(9999f, "Debug temp gold retracted");
            Log(ok ? $"[APPEARANCE] → {next}" : "[APPEARANCE] Already max");
        }
        if (GUILayout.Button("Add Guild Licence", GUILayout.Height(BtnH)))
        {
            var lic = GuildLicence.Create($"lic_{Random.Range(0,1000)}", "Debug Licence",
                                          ItemCategory.Weapon, 0f);
            lic.IsActive = true;
            lic.PurchasedOnDay = MarketClock.Instance.CurrentDay;
            // We can't add directly without cost so use a zero-cost licence via a back door
            // — inject it into the player's licence list via the public TryPurchaseLicence
            var freeLic = GuildLicence.Create(lic.LicenceId, lic.DisplayName, lic.Category, 0f);
            Player.Instance.TryPurchaseLicence(freeLic);
            Log($"[LICENCE] Added: {lic.DisplayName}");
        }
        if (GUILayout.Button("Trigger Protection Racket", GUILayout.Height(BtnH)))
        {
            var config = TierHurdleConfig.CreateProtectionRacket();
            var hurdle = new TierHurdle(config, MarketClock.Instance.CurrentDay, 2);
            // Inject via reflection-free internal — we expose a method for debug
            SocialTierManager.Instance.InjectHurdleForDebug(hurdle);
            Log("[HURDLE INJECTED] Protection Racket");
        }
        if (GUILayout.Button("Restock Merchants", GUILayout.Height(BtnH)))
        {
            _boot.RestockAll();
            Log("[RESTOCK] All merchants restocked");
        }
        if (GUILayout.Button("Trigger Festival", GUILayout.Height(BtnH)))
        {
            EconomyEngine.Instance.ApplyMarketEvent(MarketEvent.CreateFestival());
        }
        if (GUILayout.Button("Trigger Silk Shortage", GUILayout.Height(BtnH)))
        {
            EconomyEngine.Instance.ApplyMarketEvent(MarketEvent.CreateShortage("cloth_silk", "Silk"));
        }
        if (GUILayout.Button("+30 Rep (Bram)", GUILayout.Height(BtnH)))
        {
            ReputationSystem.Instance?.RecordFairDeal("merchant_bram", 30f);
            Log("[CHEAT] +30 rep with Bram");
        }

        if (!string.IsNullOrEmpty(_lastError))
        {
            GUILayout.Space(4);
            GUILayout.Label(_lastError, _errorStyle);
        }

        GUILayout.EndVertical();
    }

    // ── Merchant panel (middle bottom) ────────────────────────────────────────
    private void DrawMerchantPanel()
    {
        if (!IsReady()) return;
        var merchants = _boot.ActiveMerchants;

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("── MERCHANTS ──", _headerStyle);

        _merchantScroll = GUILayout.BeginScrollView(_merchantScroll, GUILayout.Height(160));
        for (int i = 0; i < merchants.Count; i++)
        {
            var m = merchants[i];
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{m.Data.DisplayName} [{m.Data.Personality}] stock:{m.Stock.UsedSlots}",
                            GUILayout.Width(200));
            if (GUILayout.Button("Buy", GUILayout.Width(50), GUILayout.Height(22)))
                AutoBuyFrom(m);
            if (GUILayout.Button("Sell", GUILayout.Width(50), GUILayout.Height(22)))
                AutoSellTo(m);
            GUILayout.EndHorizontal();

            // Show stock
            foreach (var item in m.Stock.GetAllItems())
                GUILayout.Label($"  • {item.Type?.DisplayName ?? "?"} [{item.Condition}] " +
                                $"ask:{m.GetAskingPrice(item):F0}g", _subStyle);

            GUILayout.Space(4);
        }
        GUILayout.EndScrollView();

        // Player inventory
        GUILayout.Space(4);
        GUILayout.Label("── PLAYER INVENTORY ──", _subStyle);
        foreach (var item in Player.Instance.Inventory.GetAllItems())
        {
            var val = item.GetCurrentValue(EconomyEngine.Instance, SocialTierManager.Instance.CurrentTier);
            GUILayout.Label($"  • {item.Type?.DisplayName ?? "?"} [{item.Condition}] " +
                            $"paid:{item.PurchasedFor:F0}g val:{val:F0}g", _subStyle);
        }
        GUILayout.EndVertical();
    }

    // ── Log panel (right) ─────────────────────────────────────────────────────
    private void DrawLogPanel(float height)
    {
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("── EVENT LOG ──", _headerStyle);
        _logScroll = GUILayout.BeginScrollView(_logScroll, GUILayout.Height(height - 40));
        for (int i = _eventLog.Count - 1; i >= 0; i--)
            GUILayout.Label(_eventLog[i], _subStyle);
        GUILayout.EndScrollView();
        if (GUILayout.Button("Clear Log", GUILayout.Height(22)))
            _eventLog.Clear();
        GUILayout.EndVertical();
    }

    // ── Reputation panel (left col) ───────────────────────────────────────────
    private void DrawReputationPanel()
    {
        if (!IsReady() || ReputationSystem.Instance == null) return;
        var rep = ReputationSystem.Instance;

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("── MERCHANT REPUTATION ──", _headerStyle);
        _reputationScroll = GUILayout.BeginScrollView(_reputationScroll, GUILayout.Height(140));
        foreach (var m in _boot.ActiveMerchants)
        {
            float score  = rep.GetReputation(m.Data.MerchantId);
            var   perks  = rep.GetUnlockedPerks(m.Data.MerchantId);
            string perkStr = perks.Count > 0 ? $" [{perks[0]}]" : "";
            string bar = score >= 0
                ? new string('+', Mathf.RoundToInt(score / 10f))
                : new string('-', Mathf.RoundToInt(-score / 10f));
            GUILayout.Label($"{m.Data.DisplayName,-8} {score,5:F0}  {bar}{perkStr}", _subStyle);
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();
    }

    // ── Market events panel (mid col) ────────────────────────────────────────
    private void DrawMarketEventsPanel()
    {
        if (!IsReady()) return;
        var events = EconomyEngine.Instance.GetActiveEvents();

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label($"── MARKET EVENTS ({events.Count}) ──", _headerStyle);
        if (events.Count == 0)
        {
            GUILayout.Label("  (market calm)", _subStyle);
        }
        else
        {
            foreach (var ev in events)
            {
                int today   = MarketClock.Instance.CurrentDay;
                int daysLeft = ev.EndDay - today;
                GUILayout.Label($"★ {ev.Config.DisplayName}  ({daysLeft}d left)", _subStyle);
                if (ev.Config.PriceModifiers != null)
                    foreach (var mod in ev.Config.PriceModifiers)
                        GUILayout.Label($"  {mod.ItemTypeId}: ×{mod.Multiplier:F1}", _subStyle);
            }
        }
        GUILayout.EndVertical();
    }

    // ── Intel panel (mid col) ─────────────────────────────────────────────────
    private void DrawIntelPanel()
    {
        if (!IsReady() || InformationNetwork.Instance == null) return;
        var tips = InformationNetwork.Instance.GetAllTips();

        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label($"── INTEL / TIPS ({tips.Count}) ──", _headerStyle);
        _intelScroll = GUILayout.BeginScrollView(_intelScroll, GUILayout.Height(130));
        if (tips.Count == 0)
        {
            GUILayout.Label("  (no tips yet — trade or end days)", _subStyle);
        }
        else
        {
            foreach (var tip in tips)
            {
                string owned = tip.IsPurchased ? "✓" : $"{tip.GoldValue:F0}g";
                GUILayout.Label($"[{owned}] {tip.Description}", _subStyle);
                if (!tip.IsPurchased)
                {
                    if (GUILayout.Button($"Buy ({tip.GoldValue:F0}g)", GUILayout.Height(20)))
                    {
                        var bought = InformationNetwork.Instance.BuyTip(tip.TipId, tip.GoldValue);
                        Log(bought != null
                            ? $"[INTEL] Bought: {bought.Description}"
                            : "[INTEL] Can't afford tip");
                    }
                }
            }
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();
    }

    // ── Simulation helpers ────────────────────────────────────────────────────

    private void SimulateEndDay(int count)
    {
        for (int d = 0; d < count; d++)
        {
            // ProgressionManager.AdvanceDay handles rent
            ProgressionManager.Instance.AdvanceDay();

            // Hurdle evaluation
            SocialTierManager.Instance.EvaluateDailyHurdles();

            // Goal check
            ProgressionManager.Instance.CheckGoalCompletion();

            // Economy decay + expired event cleanup
            EconomyEngine.Instance.DecayPressure(1f);

            // Reputation decay
            ReputationSystem.Instance?.AdvanceDay();

            // Age intel tips
            InformationNetwork.Instance?.AgeTips(1);

            // Rivals compete for stock before next day
            var allMerchants = _boot.ActiveMerchants;
            var rival = _boot.GetRival();
            if (rival != null)
                rival.EvaluateMarket(allMerchants);

            // Chance player overhears free gossip
            InformationNetwork.Instance?.OverhearGossip(SocialTierManager.Instance.CurrentTier);

            // Advance clock
            MarketClock.Instance.AdvanceDay();

            // Restock
            _boot.RestockAll();

            Log($"[DAY END] Day {MarketClock.Instance.CurrentDay - 1} → {MarketClock.Instance.CurrentDay}  gold:{Player.Instance.Wallet.Gold:F0}g");
        }
    }

    /// <summary>Instant buy: player buys cheapest item from merchant at asking price.</summary>
    private void AutoBuyFrom(Merchant m)
    {
        var items = m.Stock.GetAllItems();
        if (items.Count == 0) { Log($"[BUY] {m.Data.DisplayName} has no stock"); return; }

        var item  = items[0];
        float ask = m.GetAskingPrice(item);

        if (!Player.Instance.Wallet.CanAfford(ask))
        {
            Log($"[BUY FAIL] Need {ask:F0}g, have {Player.Instance.Wallet.Gold:F0}g");
            return;
        }

        var offer = new Offer
        {
            Type           = OfferType.BuyFromMerchant,
            ItemsRequested = new List<Item> { item },
            GoldRequested  = ask,
            OffererId      = "player",
            Timestamp      = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        var session = new NegotiationSession(m);
        session.PlayerMakesOffer(offer);

        if (session.State == NegotiationState.MerchantCountered)
        {
            // Accept counter immediately in auto mode
            session.PlayerAccepts();
        }
    }

    /// <summary>Instant sell: player sells first inventory item to merchant.</summary>
    private void AutoSellTo(Merchant m)
    {
        var items = Player.Instance.Inventory.GetAllItems();
        if (items.Count == 0) { Log("[SELL FAIL] Player inventory empty"); return; }

        var item    = items[0];
        float maxPay = m.GetMaximumPayPrice(item);

        var offer = new Offer
        {
            Type         = OfferType.SellToMerchant,
            ItemsOffered = new List<Item> { item },
            GoldOffered  = maxPay,
            OffererId    = "player",
            Timestamp    = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        var session = new NegotiationSession(m);
        session.PlayerMakesOffer(offer);

        if (session.State == NegotiationState.MerchantCountered)
            session.PlayerAccepts();
    }

    // ── Utilities ─────────────────────────────────────────────────────────────

    private void Log(string msg)
    {
        _eventLog.Add($"[D{MarketClock.Instance?.CurrentDay ?? 0}] {msg}");
        if (_eventLog.Count > 100) _eventLog.RemoveAt(0);
        Debug.Log(msg);
    }

    private static bool IsReady() =>
        Player.Instance != null && SocialTierManager.Instance != null &&
        MarketClock.Instance != null && ProgressionManager.Instance != null;

    private void EnsureStyles()
    {
        if (_stylesInitialised) return;
        _headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            normal    = { textColor = new Color(1f, 0.85f, 0.3f) }
        };
        _subStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            normal   = { textColor = new Color(0.8f, 0.8f, 0.8f) }
        };
        _errorStyle = new GUIStyle(GUI.skin.label)
        {
            wordWrap = true,
            normal   = { textColor = new Color(1f, 0.3f, 0.3f) }
        };
        _stylesInitialised = true;
    }
}
