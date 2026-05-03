# Vrstva 5: Smart Money — sledování chytrých peněz

> **Cluster signál (3+ smart money kupují za 5 min) je jedním z nejsilnějších signálů co existují.**

**Váha v scoring: 20 bodů (max)**

---

## Co je "Smart Money"

**Smart Money wallet** = wallet s prokazatelnou historií úspěchu v memecoin tradingu.

### Definice (kvantitativní)

```python
def is_smart_money(wallet):
    history = get_wallet_history(wallet, days=90)
    
    # Kritérium 1: Win rate
    win_rate = history.profitable_trades / history.total_trades
    if win_rate < 0.40:
        return False
    
    # Kritérium 2: Net P&L (po fees)
    if history.net_pnl < 50_000:  # USD
        return False
    
    # Kritérium 3: Gem rate (kolik tradů udělalo 10×+)
    gems = [t for t in history.trades if t.multiplier >= 10]
    gem_rate = len(gems) / history.total_trades
    if gem_rate < 0.05:  # alespoň 5% tradů jsou gems
        return False
    
    # Kritérium 4: Konzistence (ne jeden lucky trade)
    if history.total_trades < 30:
        return False
    
    return True
```

---

## Tiers smart money

### Tier 1: KOL (Key Opinion Leader) Wallets
**Definice:** Veřejně známé peněženky úspěšných traderů.

**Příklady (Solana):**
- Wallety s veřejně linknutým Twitter accountem
- Tradeři s 50k+ followery na X
- "Crypto influencers" co reálně tradují (ne jen propagují)

**Síla signálu:** Slabší. Ostatní je sledují, takže hype je rychle replicated.

---

### Tier 2: Whale Wallets
**Definice:** Velmi velké wallety s dlouhodobou historií úspěchu.

**Charakteristika:**
- Net worth > $1M v crypto
- Hold time obvykle > 4 hodiny
- Konzistentní zisky

**Síla signálu:** Silná. Whales přesouvají velké částky a často ovlivní cenu.

---

### Tier 3: Hidden Gems (nejcennější)
**Definice:** Méně známé peněženky s vynikající historií, které ještě nejsou na radaru aggregator nástrojů.

**Jak je najít:**
1. Vezmi 10 tokenů co nedávno udělaly 50×+
2. Najdi prvních 100 nákupů u každého
3. Zkontroluj historii těchto wallet
4. Wallety s vysokým win rate ALE pod 1000 followery na X = hidden gems

**Síla signálu:** Nejsilnější. Když oni kupují, ostatní to ještě neví.

---

## Klíčový signál: CLUSTER SIGNAL

**Definice:** 3+ smart money wallets kupují stejný token v 5-minutovém okně.

```python
def detect_cluster_signal(token, window_minutes=5):
    smart_money_buyers = []
    
    trades = get_trades(token.mint, since=token.launch_time)
    window_end = token.launch_time + timedelta(minutes=window_minutes)
    
    for trade in trades:
        if trade.timestamp > window_end:
            break
        
        if trade.is_buy and is_smart_money(trade.wallet):
            smart_money_buyers.append(trade.wallet)
    
    unique_smart_buyers = set(smart_money_buyers)
    
    return len(unique_smart_buyers) >= 3
```

**Proč je tak silný:**
- 1 smart money kupuje: může být náhoda
- 2 smart money: zajímavé, ale ne přesvědčivé
- **3+ smart money za 5 min: téměř nikdy se to nestane náhodou**

Pravděpodobnost cluster signálu na náhodném tokenu: < 0.1%
Pravděpodobnost úspěchu po cluster signálu: ~50-70%

---

## Sub-signály smart money

### 1. KOL Wallet kupuje (+10 bodů)

```python
def kol_wallet_buying(token, window=5*60):
    KOL_WALLETS = load_kol_wallet_list()  # Curated seznam
    
    trades = get_trades_in_window(token.mint, window)
    kol_buys = [t for t in trades if t.is_buy and t.wallet in KOL_WALLETS]
    
    return len(kol_buys) >= 1
```

---

### 2. Top Trader Wallet kupuje (+10 bodů)

```python
def top_trader_buying(token, window=5*60):
    """
    Top trader = wallet v top 100 na GMGN/Nansen leaderboardu
    pro Solana memecoiny.
    """
    TOP_TRADERS = load_top_traders_leaderboard()  # Top 100
    
    trades = get_trades_in_window(token.mint, window)
    top_buys = [t for t in trades if t.is_buy and t.wallet in TOP_TRADERS]
    
    return len(top_buys) >= 1
```

---

### 3. Cluster Signal (+20 bodů, nejsilnější)

**Viz výše.**

---

### 4. Verified Dev Buying Own Token (+5 bodů)

Pokud creator tokenu je verifikovaný úspěšný dev (z Vrstvy 2) a kupuje SVŮJ token = silný signál důvěry v projekt.

```python
def verified_dev_buying(token):
    if not is_verified_successful_dev(token.creator_wallet):
        return False
    
    # Sleduj jestli creator přidává do své pozice (ne prodává)
    initial_balance = token.creator_wallet.initial_token_balance
    current_balance = token.creator_wallet.current_token_balance
    
    return current_balance > initial_balance
```

---

## Falešné signály — pozor!

### 1. Sponsored buys

Někteří KOL přijímají platbu za to že koupí token. Jejich nákup tedy NEznamená důvěru v projekt.

**Detekce:**
- Sleduj historický pattern KOL wallety
- Pokud rapidně střídá pozice na různých tokenech (každý 5-10 minut nový), je to sponzorovaný hype, ne real edge

```python
def is_sponsored_kol(kol_wallet):
    recent_trades = get_recent_trades(kol_wallet, hours=24)
    
    # Rotuje pozice rychle?
    avg_hold_time = sum(t.hold_duration for t in recent_trades) / len(recent_trades)
    
    if avg_hold_time < timedelta(minutes=20):
        return True  # příliš rychlá rotace = sponzor
    
    return False
```

---

### 2. Bot napodobující smart money

Někteří boti sledují smart money wallets a kopírují je. Když smart money začne prodávat, bot zůstane držet a "zachycuje" exit liquidity.

**Detekce:**
- Smart money wallet musí mít konzistentní hold patterns
- Bot copy-tradeři typicky kupují O 2-5 sekund později

---

## Kompletní scoring funkce

```python
def score_smart_money(token, window_minutes=5):
    """Vrátí 0-20 bodů."""
    
    score = 0
    
    # Cluster signal (NEJSILNĚJŠÍ)
    if detect_cluster_signal(token, window_minutes):
        score += 20  # max bonus, ale nedáme přes 20
        return score
    
    # Slabší signály (kombinují se)
    if kol_wallet_buying(token, window_minutes * 60):
        score += 10
    
    if top_trader_buying(token, window_minutes * 60):
        score += 10
    
    if verified_dev_buying(token):
        score += 5
    
    # Filtrace falešných signálů
    suspicious_kols = count_sponsored_kols_buying(token)
    if suspicious_kols > 0:
        score -= suspicious_kols * 3  # penalizace za sponzory
    
    return max(0, min(20, score))
```

---

## Jak budovat vlastní seznam smart money

### Strategie 1: Reverse engineering úspěšných tokenů

```python
def discover_smart_money(timeframe_days=30, min_multiplier=20):
    """
    Najdi wallety co konzistentně kupují tokeny PŘED tím
    než udělají velký pump.
    """
    successful_tokens = get_tokens_with_pump(
        days=timeframe_days,
        min_multiplier=min_multiplier
    )
    
    early_buyer_counts = {}
    for token in successful_tokens:
        first_50_buyers = get_first_n_buyers(token, n=50)
        for buyer in first_50_buyers:
            early_buyer_counts[buyer.wallet] = \
                early_buyer_counts.get(buyer.wallet, 0) + 1
    
    # Wallety co byly mezi prvními kupci u 5+ úspěšných tokenů
    smart_money_candidates = [
        wallet for wallet, count in early_buyer_counts.items()
        if count >= 5
    ]
    
    # Verifikuj P&L historii
    verified = []
    for wallet in smart_money_candidates:
        if is_smart_money(wallet):
            verified.append(wallet)
    
    return verified
```

---

### Strategie 2: Sledování cluster akcí

Když 3+ neznámé wallety kupují stejný token, zaznamenej je. Pokud token uspěje (10×+), pravděpodobně to byly smart money. Po 10 takových potvrzeních máš spolehlivou wallet pro tracking.

```python
def cluster_discovery_engine():
    """Běží 24/7, hledá cluster signály a verifikuje je zpětně."""
    
    while True:
        clusters = detect_all_active_clusters()
        
        for cluster in clusters:
            # Po 4 hodinách zkontroluj jestli token udělal 10×
            wait(timedelta(hours=4))
            
            if cluster.token.peak_multiplier >= 10:
                # Cluster wallets jsou pravděpodobně smart money
                for wallet in cluster.wallets:
                    update_wallet_score(wallet, +1)
            
            # Wallets s 10+ confirmed clusters → smart money list
            promote_to_smart_money_if_threshold_met()
```

---

## API zdroje pro smart money tracking

| Nástroj | Co dává | Klíčový endpoint |
|---------|---------|-----------------|
| **GMGN.ai** | Pre-classified smart money | `/api/v1/smart_money/wallets` |
| **Nansen** | Wallet labels (Smart Money, KOL, atd.) | `/api/wallet-labels` |
| **WalletFinder.ai** | Cross-chain wallet discovery | API + dashboard |
| **KOLScan** | KOL wallet seznam | Web scraping nebo API |
| **Dune Analytics** | Custom SQL queries | Dune API |
| **Cielo Finance** | P&L tracking | Free tier |

---

## Praktické příklady

### Příklad 1: Cluster Signal (+20 bodů, jackpot)
```
Token: MOON (T+3min)
- Wallet 7xKj... (verified smart money, $400k P&L) → BUY 1.5 SOL
- Wallet 9pNm... (top 50 trader) → BUY 0.8 SOL
- Wallet 4tRe... (KOL, 12k followers) → BUY 1.0 SOL

3 smart money buyers in 3 minutes
→ CLUSTER SIGNAL ACTIVATED
→ Score: 20/20
→ ALERT: STRONG BUY SIGNAL
```

### Příklad 2: Lone KOL (+10 bodů)
```
Token: ABC
- 1 KOL wallet kupuje
- Žádný cluster
- Žádný other smart money
→ Score: 10/20
```

### Příklad 3: Sponsored KOL (penalizace)
```
Token: SCAM_PROMO
- 2 KOL wallets kupují
- ALE: oba KOL rotovali 8 jiných tokenů za posledních 24h
- Detected as sponsored
→ Score: 10 - 6 (penalizace) = 4/20
```

---

## Související

- [02-dev-wallet.md](./02-dev-wallet.md) — verified dev může být sám smart money
- [04-liquidity-velocity.md](./04-liquidity-velocity.md) — smart money zvyšuje avg trade size
- [99-scoring-algoritmus.md](./99-scoring-algoritmus.md) — cluster signal + velocity = nejsilnější kombinace
