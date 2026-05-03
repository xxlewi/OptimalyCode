# Vrstva 4: Liquidity Velocity — akademicky #1 prediktor graduace

> **Z arXiv paperu (Pump.fun research, 2026):** "Liquidity velocity je JEDINÝ NEJINFORMATIVNĚJŠÍ prediktor úspěchu tokenu (graduace na DEX)."

**Váha v scoring: 20 bodů (max)**

---

## Co je liquidity velocity

**Definice:** Rychlost s jakou se hromadí likvidita v tokenu během prvních minut po launchi.

```
TOKEN A (vysoká velocity):
  T+0:30   — 5 tradů, průměr 0.8 SOL = 4 SOL added
  T+1:00   — 10 tradů, průměr 1.2 SOL = 12 SOL added
  T+2:00   — 25 tradů, průměr 1.5 SOL = 37.5 SOL added
  → Likvidita roste EXPONENCIÁLNĚ
  → Pravděpodobnost úspěchu: VYSOKÁ

TOKEN B (nízká velocity):
  T+0:30   — 50 tradů, průměr 0.05 SOL = 2.5 SOL added
  T+1:00   — 80 tradů, průměr 0.05 SOL = 4 SOL added
  T+2:00   — 120 tradů, průměr 0.05 SOL = 6 SOL added
  → Likvidita roste LINEÁRNĚ, malé tradů
  → Wash trading bot, žádný real demand
  → Pravděpodobnost úspěchu: NÍZKÁ
```

---

## Klíčový insight z výzkumu

> "Successful tokens are characterized by **strong early momentum**, where liquidity concentrates rapidly in a small number of trades. In contrast, **prolonged accumulation through many small transactions** typically signals weak collective engagement and frequently precedes stagnation."

**Překlad:** Lepší 5 velkých tradů než 100 malých.

```
GOOD: 5 × 1 SOL = 5 SOL ✅
BAD:  100 × 0.05 SOL = 5 SOL ❌

Stejná celková likvidita, ale:
- 5 velkých tradů = 5 přesvědčených investorů
- 100 malých tradů = 1 bot dělající wash trading
```

---

## 3 metriky liquidity velocity

### 1. Trade Count v Časovém Okně

**Otázka:** Kolik tradů proběhlo v prvních N minutách?

```python
def get_trade_count(token, window_minutes=5):
    trades = get_trades(token.mint, since=token.launch_time)
    window_end = token.launch_time + timedelta(minutes=window_minutes)
    
    return len([t for t in trades if t.timestamp <= window_end])
```

**Thresholdy (první 5 minut):**
- 50+: silný zájem (+5 bodů)
- 20-50: zdravý (+3 body)
- 5-20: slabý (0 bodů)
- < 5: mrtvý (-5 bodů)

---

### 2. Průměrná Velikost Tradu

**Otázka:** Jsou trady "vážné" nebo wash trading?

```python
def get_avg_trade_size(token, window_minutes=5):
    trades = get_trades_in_window(token.mint, window_minutes)
    
    if not trades:
        return 0
    
    return sum(t.amount_sol for t in trades) / len(trades)
```

**Thresholdy:**
- > 0.5 SOL: vážní investoři (+5 bodů)
- 0.1-0.5 SOL: mix (+2 body)
- < 0.1 SOL: dust trading (0 bodů, podezřelé)

---

### 3. Liquidity Growth Curve Shape

**Otázka:** Roste likvidita exponenciálně, lineárně, nebo stagnuje?

```python
def classify_growth_curve(token):
    # Liquidity v 1, 3, 5 minutách
    liq_at_1m = get_liquidity_at(token, t=60)
    liq_at_3m = get_liquidity_at(token, t=180)
    liq_at_5m = get_liquidity_at(token, t=300)
    
    if liq_at_1m == 0:
        return "DEAD"
    
    growth_3m = liq_at_3m / liq_at_1m
    growth_5m = liq_at_5m / liq_at_1m
    
    # Exponenciální: roste >2× každé 2 minuty
    if growth_3m >= 2 and growth_5m >= 4:
        return "EXPONENTIAL"
    
    # Lineární: roste stabilně
    if growth_3m >= 1.5 and growth_5m >= 2:
        return "LINEAR"
    
    # Stagnace: téměř neroste
    if growth_5m < 1.3:
        return "STAGNANT"
    
    return "MODERATE"
```

**Score:**
- EXPONENTIAL: +10 bodů
- LINEAR: +5 bodů
- MODERATE: +2 body
- STAGNANT: -5 bodů
- DEAD: -10 bodů

---

## Wash Trading Detection

Někdy boty dělají umělý objem aby token vypadal aktivní. Detekce:

```python
def detect_wash_trading(token, window_minutes=5):
    trades = get_trades_in_window(token.mint, window_minutes)
    
    wash_signals = 0
    
    # Signál 1: Stejné wallety obchodují tam a zpět
    wallet_round_trips = 0
    for wallet in get_unique_traders(trades):
        wallet_trades = [t for t in trades if t.wallet == wallet]
        buys = [t for t in wallet_trades if t.is_buy]
        sells = [t for t in wallet_trades if t.is_sell]
        
        if len(buys) >= 2 and len(sells) >= 2:
            wallet_round_trips += 1
    
    if wallet_round_trips >= 5:
        wash_signals += 1
    
    # Signál 2: Identický amount v každém tradu (boti)
    amounts = [t.amount_sol for t in trades]
    most_common_amount = Counter(amounts).most_common(1)[0][1]
    if most_common_amount > len(trades) * 0.40:  # 40%+ tradů má identický amount
        wash_signals += 1
    
    # Signál 3: Dust trades (extrémně malé)
    dust_trades = [t for t in trades if t.amount_sol < 0.01]
    if len(dust_trades) > len(trades) * 0.50:
        wash_signals += 1
    
    return wash_signals >= 2  # 2+ signály = wash trading
```

**Akce:** Pokud wash trading detected → -10 bodů (penalizace, ne auto-fail).

---

## Bonding Curve Progress

Specifický pro Pump.fun — sleduj rychlost progresu na bonding curve:

```python
def calc_bonding_curve_progress_rate(token):
    """
    Vrátí % progresu k graduation za minutu.
    Graduation = 100% progresu.
    """
    if not token.is_pumpfun:
        return None
    
    # Pump.fun API vrací bonding_curve_progress (0-100)
    progress_at_1m = get_bonding_curve_progress(token, t=60)
    progress_at_5m = get_bonding_curve_progress(token, t=300)
    
    if progress_at_5m == 0:
        return 0
    
    # % za minutu
    rate = (progress_at_5m - progress_at_1m) / 4  # 4 minuty rozdíl
    
    return rate
```

**Thresholdy:**
- > 10% / minutu: rapid (+5 bodů, na cestě k graduation)
- 5-10% / minutu: solid (+3 body)
- 1-5% / minutu: slow (0 bodů)
- < 1% / minutu: stagnating (-3 body)

---

## Kompletní scoring funkce

```python
def score_liquidity_velocity(token, window_minutes=5):
    """Vrátí 0-20 bodů."""
    
    score = 0
    
    # 1. Trade count
    trade_count = get_trade_count(token, window_minutes)
    if trade_count >= 50:
        score += 5
    elif trade_count >= 20:
        score += 3
    elif trade_count < 5:
        score -= 5
    
    # 2. Avg trade size
    avg_size = get_avg_trade_size(token, window_minutes)
    if avg_size >= 0.5:
        score += 5
    elif avg_size >= 0.1:
        score += 2
    
    # 3. Growth curve
    curve = classify_growth_curve(token)
    growth_scores = {
        "EXPONENTIAL": 10,
        "LINEAR": 5,
        "MODERATE": 2,
        "STAGNANT": -5,
        "DEAD": -10,
    }
    score += growth_scores.get(curve, 0)
    
    # 4. Wash trading penalty
    if detect_wash_trading(token, window_minutes):
        score -= 10
    
    # 5. Bonding curve progress (Pump.fun specific)
    bc_rate = calc_bonding_curve_progress_rate(token)
    if bc_rate is not None:
        if bc_rate >= 10:
            score += 5
        elif bc_rate >= 5:
            score += 3
        elif bc_rate < 1:
            score -= 3
    
    return max(0, min(20, score))
```

---

## API zdroje pro liquidity tracking

| Nástroj | Co dává | Endpoint |
|---------|---------|----------|
| **PumpPortal WebSocket** | Real-time trade stream | `subscribeTokenTrade` |
| **DexScreener API** | OHLCV + volume | `/latest/dex/tokens/{address}` |
| **Bitquery** | Detailní DEX trades | GraphQL `Solana.DEXTrades` |
| **Birdeye API** | Liquidity history | `/defi/history` |
| **Solana RPC** | Pool reserves direct | `getAccountInfo` na pool |

---

## Praktické příklady

### Příklad 1: Exponential Growth (+18 bodů)
```
Token: ROCKET (5 minut po launchi)
- Trade count: 78 ✅ (+5)
- Avg trade size: 0.85 SOL ✅ (+5)
- Growth curve: EXPONENTIAL ✅ (+10)
  - 1m: 4 SOL
  - 3m: 18 SOL
  - 5m: 52 SOL
- Wash trading: NO ✅
- BC progress: 12%/min ✅ (+5)
→ Score: 25 → cap at 20
```

### Příklad 2: Wash Trading (slabé)
```
Token: PUMP123 (5 minut)
- Trade count: 234 ❓ (vypadá hodně)
- Avg trade size: 0.04 SOL ❌
- Growth curve: STAGNANT ❌ (-5)
- Wash trading detected: YES (-10)
  - 89% tradů má identický amount 0.05 SOL
  - 12 wallet dělá round trips
- BC progress: 0.3%/min ❌ (-3)
→ Score: 0 (lower bound)
```

### Příklad 3: Slow Burner (může být good)
```
Token: SLOW (5 minut)
- Trade count: 18 (slabší)
- Avg trade size: 1.2 SOL ✅ (+5)
  - jen málo tradů, ale velkých
- Growth curve: LINEAR ✅ (+5)
- Wash trading: NO
- BC progress: 4%/min (+3)
→ Score: 13/20
```

---

## Časový aspekt

**Důležité:** Velocity score má smysl měřit v různých časových oknech podle životního cyklu tokenu:

```
T+0 až T+1min:    Příliš brzy, málo dat
T+1 až T+5min:    HLAVNÍ MĚŘENÍ — tady rozhodneme
T+5 až T+15min:   Validační měření (pokud jsme koupili, sleduj)
T+15 až T+60min:  Late confirmation (pro post-graduation)
T+1h+:            Mimo působnost této vrstvy
```

---

## Související

- [03-holder-distribuce.md](./03-holder-distribuce.md) — bundling se projeví v wash trading detection
- [05-smart-money.md](./05-smart-money.md) — velcí tradeři (smart money) zvyšují avg trade size
- [99-scoring-algoritmus.md](./99-scoring-algoritmus.md) — kombinace velocity + smart money je nejsilnější
