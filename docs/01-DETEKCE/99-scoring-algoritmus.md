# Scoring Algoritmus — jak to celé dát dohromady

> **Tady se 6 vrstev detekce + narrative multiplier spojí do jediného skóre 0-150.**

---

## Architektura systému

```
                    NEW TOKEN DETECTED
                          │
                          ▼
          ┌──────────────────────────────┐
          │  V1: BEZPEČNOST (filtr)       │
          │  Pass nebo SKIP               │
          └──────────────┬────────────────┘
                         │ pass
                         ▼
          ┌──────────────────────────────┐
          │  V2: DEV WALLET               │
          │  Auto-fail nebo 0-25 bodů     │
          └──────────────┬────────────────┘
                         │ score
                         ▼
          ┌──────────────────────────────┐
          │  V3: HOLDER DISTRIBUCE        │
          │  Auto-fail nebo 0-25 bodů     │
          └──────────────┬────────────────┘
                         │ score
                         ▼
          ┌──────────────────────────────┐
          │  V4: LIQUIDITY VELOCITY       │
          │  0-20 bodů                    │
          └──────────────┬────────────────┘
                         │ score
                         ▼
          ┌──────────────────────────────┐
          │  V5: SMART MONEY              │
          │  0-20 bodů                    │
          └──────────────┬────────────────┘
                         │ score
                         ▼
          ┌──────────────────────────────┐
          │  V6: SOCIAL SIGNALS           │
          │  0-10 bodů (BONUS)            │
          └──────────────┬────────────────┘
                         │ subtotal
                         ▼
          ┌──────────────────────────────┐
          │  NARRATIVE MULTIPLIER         │
          │  × 0.7 - 1.5                  │
          └──────────────┬────────────────┘
                         │
                         ▼
                  FINÁLNÍ SKÓRE: 0-150

                  ≥ 100   STRONG BUY (rare)
                  75-100  BUY
                  60-75   WATCH
                  < 60    SKIP
```

---

## Kompletní scoring funkce

```python
from dataclasses import dataclass
from typing import Optional

@dataclass
class TokenScore:
    """Výsledek scoring procesu."""
    token_address: str
    final_score: float
    
    # Detail per layer
    safety_passed: bool
    dev_wallet_score: int  # 0-25 nebo -1 (auto-fail)
    holder_score: int       # 0-25 nebo -1 (auto-fail)
    velocity_score: int     # 0-20
    smart_money_score: int  # 0-20
    social_score: int       # 0-10
    
    narrative_multiplier: float
    subtotal: int
    
    # Decision
    action: str  # "STRONG_BUY", "BUY", "WATCH", "SKIP", "DISQUALIFIED"
    reason: str  # human-readable důvod


def score_token(token, market_state) -> TokenScore:
    """
    Hlavní scoring funkce.
    
    Args:
        token: Token object (mint, creator, holders, trades, etc.)
        market_state: Aktuální stav trhu (current narrative, atd.)
    
    Returns:
        TokenScore s detailním breakdownem
    """
    
    # ─────────────────────────────────────────
    # VRSTVA 1: BEZPEČNOST (filtr)
    # ─────────────────────────────────────────
    safety = safety_check(token)
    
    if safety["status"] == "FAIL":
        return TokenScore(
            token_address=token.address,
            final_score=0,
            safety_passed=False,
            dev_wallet_score=0,
            holder_score=0,
            velocity_score=0,
            smart_money_score=0,
            social_score=0,
            narrative_multiplier=0,
            subtotal=0,
            action="DISQUALIFIED",
            reason=f"Safety failed: {safety['failed_checks']}"
        )
    
    # ─────────────────────────────────────────
    # VRSTVA 2: DEV WALLET
    # ─────────────────────────────────────────
    dev_score = score_dev_wallet(token.creator_wallet, token)
    
    if dev_score == -1:  # auto-fail
        return TokenScore(
            token_address=token.address,
            final_score=0,
            safety_passed=True,
            dev_wallet_score=-1,
            holder_score=0,
            velocity_score=0,
            smart_money_score=0,
            social_score=0,
            narrative_multiplier=0,
            subtotal=0,
            action="DISQUALIFIED",
            reason="Dev wallet auto-fail (serial rugger / dumping / bundling)"
        )
    
    # ─────────────────────────────────────────
    # VRSTVA 3: HOLDER DISTRIBUCE
    # ─────────────────────────────────────────
    holder_score = score_holder_distribution(token)
    
    if holder_score == -1:  # auto-fail
        return TokenScore(
            token_address=token.address,
            final_score=0,
            safety_passed=True,
            dev_wallet_score=dev_score,
            holder_score=-1,
            velocity_score=0,
            smart_money_score=0,
            social_score=0,
            narrative_multiplier=0,
            subtotal=0,
            action="DISQUALIFIED",
            reason="Holder distribution auto-fail (sybil / single funder)"
        )
    
    # ─────────────────────────────────────────
    # VRSTVA 4: LIQUIDITY VELOCITY
    # ─────────────────────────────────────────
    velocity_score = score_liquidity_velocity(token)
    
    # ─────────────────────────────────────────
    # VRSTVA 5: SMART MONEY
    # ─────────────────────────────────────────
    smart_money_score = score_smart_money(token)
    
    # ─────────────────────────────────────────
    # VRSTVA 6: SOCIAL SIGNALS (bonus)
    # ─────────────────────────────────────────
    social_score = score_social_signals(token)
    
    # ─────────────────────────────────────────
    # SUBTOTAL (0-100)
    # ─────────────────────────────────────────
    subtotal = (
        dev_score +           # 0-25
        holder_score +        # 0-25
        velocity_score +      # 0-20
        smart_money_score +   # 0-20
        social_score          # 0-10
    )
    
    # ─────────────────────────────────────────
    # NARRATIVE MULTIPLIER (0.7 - 1.5)
    # ─────────────────────────────────────────
    multiplier = calc_narrative_multiplier(token, market_state)
    
    # ─────────────────────────────────────────
    # FINAL SCORE (0-150)
    # ─────────────────────────────────────────
    final_score = subtotal * multiplier
    
    # ─────────────────────────────────────────
    # DECISION
    # ─────────────────────────────────────────
    if final_score >= 100:
        action = "STRONG_BUY"
        reason = f"Excellent across all layers (score {final_score:.1f})"
    elif final_score >= 75:
        action = "BUY"
        reason = f"Solid signal (score {final_score:.1f})"
    elif final_score >= 60:
        action = "WATCH"
        reason = f"Borderline, monitor for improvements (score {final_score:.1f})"
    else:
        action = "SKIP"
        reason = f"Insufficient signal (score {final_score:.1f})"
    
    return TokenScore(
        token_address=token.address,
        final_score=final_score,
        safety_passed=True,
        dev_wallet_score=dev_score,
        holder_score=holder_score,
        velocity_score=velocity_score,
        smart_money_score=smart_money_score,
        social_score=social_score,
        narrative_multiplier=multiplier,
        subtotal=subtotal,
        action=action,
        reason=reason
    )
```

---

## Praktický workflow (real-time)

```
KAŽDOU SEKUNDU (24/7 background process):

1. PumpPortal WebSocket → nový token detected
   ↓
2. RYCHLÝ filter (< 1 sekunda):
   - Mint/Freeze/LP check
   - Honeypot simulace
   ↓ (pokud projde)
3. DEV WALLET check (1-2 sekundy):
   - GMGN.ai API: kdo je creator?
   - Historie creator wallety
   ↓ (pokud čistý)
4. HOLDER snapshot (každých 30s první 5 min):
   - Birdeye API: top holders
   - Sybil detection (similar amounts?)
   ↓
5. LIQUIDITY VELOCITY tracker (continuous):
   - Sleduj trades real-time
   - Počítej velocity score
   ↓
6. SMART MONEY check (každých 30s):
   - GMGN.ai: kupuje smart money?
   - Cluster signal detection
   ↓
7. SOCIAL SIGNALS (každou minutu):
   - opt-playwright: Twitter/Telegram scraping
   - Lokální LLM: sentiment
   ↓
8. NARRATIVE multiplier (cached, refresh každou hodinu):
   - Aktuální dominant narrative
   - Token kategorizace
   ↓
9. AI SCORING:
   - score_token(token, market_state)
   - Vrátí TokenScore
   ↓
10. DECISION:
    if action == "STRONG_BUY":
        → Telegram alert
        → Auto-buy (pokud auto-trade enabled)
    elif action == "BUY":
        → Telegram alert
        → Manual confirmation
    elif action == "WATCH":
        → Add to watchlist
        → Re-score každou minutu
    else:
        → Discard
```

---

## Threshold tuning podle market regime

Trh není stabilní — thresholdy by měly být dynamické.

```python
def get_dynamic_thresholds(market_state):
    """
    Adjust thresholdy podle aktuálního stavu trhu.
    """
    if market_state.regime == "BULL_PEAK":
        # Hodně tokenů uspěje, můžeme být méně přísní
        return {
            "strong_buy": 90,
            "buy": 70,
            "watch": 55,
        }
    
    elif market_state.regime == "BEAR_COOLING":
        # Málo tokenů uspěje, buď velmi přísný
        return {
            "strong_buy": 110,
            "buy": 85,
            "watch": 70,
        }
    
    else:  # NEUTRAL
        return {
            "strong_buy": 100,
            "buy": 75,
            "watch": 60,
        }
```

---

## Konkrétní příklad scoring od A do Z

### Token: PEPE2 (hypotetický)

```
T+0s:   Token vytvořen na Pump.fun
T+1s:   PumpPortal WebSocket → bot detekuje

T+2s:   ─────────────────────────────────────
        VRSTVA 1: BEZPEČNOST
        ─────────────────────────────────────
        ✅ Mint authority: revoked
        ✅ Freeze authority: revoked
        ✅ LP locked (Pump.fun managed)
        ✅ Not honeypot (sell simulation OK)
        → PASS

T+3s:   ─────────────────────────────────────
        VRSTVA 2: DEV WALLET
        ─────────────────────────────────────
        Creator: 9pNm...x2Bv
        - Vytvořil 4 tokeny za 6 měsíců
        - 2 graduated, 1 stále $100k+ MC
        - 1 selhal (no rug pull)
        - Wallet age: 8 měsíců
        → Verified Successful Dev: +15
        → Wallet age OK: 0
        → Dev not dumping (yet): 0
        → Score: 15/25

T+15s:  ─────────────────────────────────────
        VRSTVA 3: HOLDER DISTRIBUCE
        (po 15 sekundách trading aktivity)
        ─────────────────────────────────────
        - 8 unique holderů
        - Top holder: 12% supply (creator)
        - Top 10: 23% supply → +8
        - Žádné identical amounts → 0
        - Funder concentration: 0.05 → 0
        - Žádné fresh wallet cluster → 0
        → Score: 8/25 (pouze 15 sekund, dynamicky se aktualizuje)

T+60s:  ─────────────────────────────────────
        VRSTVA 3: HOLDER DISTRIBUCE (refresh)
        ─────────────────────────────────────
        - 47 unique holderů (rapidly growing)
        - Top 10: 14% supply → +15 (>10 unique = +0 stale)
        → Score updated: 15/25

T+120s: ─────────────────────────────────────
        VRSTVA 4: LIQUIDITY VELOCITY
        ─────────────────────────────────────
        - Trade count: 18 v prvních 2 minutách (+3)
        - Avg trade size: 0.65 SOL (+5)
        - Growth curve: EXPONENTIAL (+10)
        - Wash trading: NO
        - BC progress: 8%/min (+3)
        → Score: 21 → cap 20/20

T+150s: ─────────────────────────────────────
        VRSTVA 5: SMART MONEY
        ─────────────────────────────────────
        T+30s:  Wallet 7xKj... (smart money) → BUY 1.2 SOL
        T+60s:  Wallet 4tRe... (KOL, 12k) → BUY 0.8 SOL
        T+95s:  Wallet 2yHb... (top trader) → BUY 1.5 SOL
        
        → CLUSTER SIGNAL DETECTED (3 smart money in <5min)
        → Score: 20/20 (max bonus)

T+180s: ─────────────────────────────────────
        VRSTVA 6: SOCIAL SIGNALS
        ─────────────────────────────────────
        - Twitter mentions: 12 last 5min, 8 last hour
          → Velocity ratio: ~9.0 (+10)
        - Žádný tier 1 mention yet
        - Sentiment: +0.7 (positive)
        - Žádné boty
        → Score: 10/10

        ─────────────────────────────────────
        SUBTOTAL: 15+15+20+20+10 = 80/100
        ─────────────────────────────────────

T+185s: ─────────────────────────────────────
        NARRATIVE MULTIPLIER
        ─────────────────────────────────────
        - Token category: "frog meme"
        - Current dominant narrative: "frog/animal memes" (Q1 2026)
        - Multiplier: 1.5 (50% bonus)

        ─────────────────────────────────────
        FINAL SCORE: 80 × 1.5 = 120
        ─────────────────────────────────────
        
        → ACTION: STRONG_BUY
        → REASON: Cluster signal + verified dev + 
                  exponential velocity + hot narrative
        → ALERT: Telegram notification

T+186s: ─────────────────────────────────────
        EXECUTION
        ─────────────────────────────────────
        - Buy 0.05 SOL ($7.50) přes Photon
        - Set take-profit ladder:
          - 5×: prodej 50% pozice
          - 10×: prodej 25%
          - 50×: prodej zbytek
        - Set stop-loss: -50% from entry

  ────────────────────────────────────────
  SUBSEQUENT TIMELINE (jak to dopadne):
  ────────────────────────────────────────
  T+10min:  Cena +200% (drží)
  T+30min:  Cena +500%, prodej 50% → $22.50 zisk
  T+1h:     Cena +1500%, prodej 25% → $30 zisk  
  T+3h:     Cena +3000%, prodej zbytek → $60 zisk
  
  CELKEM: $7.50 → $112.50 (+1400% na trade)
```

---

## Backtesting framework

Před live nasazením MUSÍŠ otestovat scoring na historických datech.

```python
def backtest_scoring_algorithm(historical_tokens, days=30):
    """
    Simulate scoring na historických tokenech a vyhodnoť accuracy.
    """
    results = {
        "strong_buy": {"hit_5x": 0, "hit_10x": 0, "rugged": 0, "total": 0},
        "buy": {"hit_5x": 0, "hit_10x": 0, "rugged": 0, "total": 0},
        "watch": {"hit_5x": 0, "hit_10x": 0, "rugged": 0, "total": 0},
        "skip": {"hit_5x": 0, "hit_10x": 0, "rugged": 0, "total": 0},
    }
    
    for token in historical_tokens:
        # Reconstruct market state at token launch
        market_state = get_market_state_at(token.launch_time)
        
        # Run scoring algorithm AS IF we were there at launch
        score_result = score_token_at_time(
            token, 
            market_state, 
            evaluation_time=token.launch_time + timedelta(minutes=5)
        )
        
        # Check actual outcome
        outcome = evaluate_token_outcome(token, hours=4)
        
        action = score_result.action.lower()
        results[action]["total"] += 1
        
        if outcome.peak_multiplier >= 5:
            results[action]["hit_5x"] += 1
        if outcome.peak_multiplier >= 10:
            results[action]["hit_10x"] += 1
        if outcome.rugged:
            results[action]["rugged"] += 1
    
    # Print metrics
    for action, stats in results.items():
        if stats["total"] > 0:
            hit_rate_5x = stats["hit_5x"] / stats["total"] * 100
            hit_rate_10x = stats["hit_10x"] / stats["total"] * 100
            rug_rate = stats["rugged"] / stats["total"] * 100
            print(f"{action}: {stats['total']} tokens")
            print(f"  Hit 5x: {hit_rate_5x:.1f}%")
            print(f"  Hit 10x: {hit_rate_10x:.1f}%")
            print(f"  Rugged: {rug_rate:.1f}%")
    
    return results
```

**Cílové metriky pro spuštění live tradingu:**
```
STRONG_BUY:  hit_5x > 50%, hit_10x > 30%, rugged < 15%
BUY:         hit_5x > 30%, hit_10x > 15%, rugged < 25%
WATCH:       (informational only)
SKIP:        hit_5x < 10% (validate that we're correctly skipping)
```

---

## Continuous improvement

Score algoritmus se má časem **učit a zlepšovat**:

```python
class ScoringAlgorithmLearner:
    def __init__(self):
        self.outcomes_db = []  # Historie všech rozhodnutí + výsledků
    
    def record_outcome(self, token_score, actual_outcome):
        """
        Zaznamenej rozhodnutí a skutečný výsledek.
        """
        self.outcomes_db.append({
            "score": token_score,
            "outcome": actual_outcome,
            "timestamp": now(),
        })
    
    def analyze_failures(self):
        """
        Najdi pattern selhání aby se daly thresholdy upravit.
        """
        # Případ A: STRONG_BUY ale rugged
        false_positives = [
            o for o in self.outcomes_db
            if o["score"].action == "STRONG_BUY" and o["outcome"].rugged
        ]
        
        # Najdi co měly tyto tokeny společného
        common_patterns = analyze_common_patterns(false_positives)
        
        # Případ B: SKIP ale udělaly 10×+
        false_negatives = [
            o for o in self.outcomes_db
            if o["score"].action == "SKIP" and o["outcome"].peak_multiplier >= 10
        ]
        
        # Co jsme přehlídli?
        missed_patterns = analyze_common_patterns(false_negatives)
        
        return {
            "false_positives": common_patterns,
            "false_negatives": missed_patterns,
        }
    
    def adjust_thresholds(self):
        """
        Auto-tune thresholdy na základě historických dat.
        """
        # ML / heuristic adjustment
        pass
```

---

## Související

- [README.md](./README.md) — přehled celé strategie
- [01-bezpecnost.md](./01-bezpecnost.md) — Vrstva 1 detail
- [02-dev-wallet.md](./02-dev-wallet.md) — Vrstva 2 detail
- [03-holder-distribuce.md](./03-holder-distribuce.md) — Vrstva 3 detail
- [04-liquidity-velocity.md](./04-liquidity-velocity.md) — Vrstva 4 detail
- [05-smart-money.md](./05-smart-money.md) — Vrstva 5 detail
- [06-social-signaly.md](./06-social-signaly.md) — Vrstva 6 detail
- [07-narrative-rotace.md](./07-narrative-rotace.md) — Multiplier detail
