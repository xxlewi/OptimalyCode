# Vrstva 3: Holder Distribuce — kdo skutečně drží token

> **Tento signál odhaluje SYBIL ATTACKS** (jeden člověk se vydává za mnoho).

**Váha v scoring: 25 bodů (max)**

---

## Proč je distribuce holderů kritická

```
ZDRAVÝ TOKEN:
  500 holderů, top 10 drží 12% supply
  → Decentralizovaná komunita, organický zájem
  → Žádný jednotlivec nemůže shodit cenu

NEZDRAVÝ TOKEN:
  500 holderů, ale 50 z nich je propojených (Sybil)
  → Vypadá to jako 500 lidí, ale je to 1 člověk
  → Když začne prodávat, cena padá do hluboka
  → Klasická manipulace
```

**Akademický výzkum:**
> "Úspěšné tokeny mají prvních 50 nákupů od 48 unikátních wallet z různých zdrojů. Neúspěšné tokeny mají těchto 50 nákupů od 5-10 propojených wallet."

---

## ZELENÉ VLAJKY (bonus body)

### 1. Top 10 holderů drží < 15% supply (+15 bodů)

**Co to znamená:** Likvidita je rozprostřená mezi mnoho holderů, žádný jednotlivec nemůže shodit cenu.

```python
def calc_top_holder_concentration(token):
    holders = get_token_holders(token.mint, limit=20)
    
    # Vyloučíme známé adresy (LP pool, burn address, atd.)
    EXCLUDED = {
        token.lp_pool_address,
        BURN_ADDRESS,
        token.lock_contract_address,
    }
    
    real_holders = [h for h in holders if h.address not in EXCLUDED]
    
    total_supply = token.total_supply
    top_10_holding = sum(h.balance for h in real_holders[:10])
    
    return top_10_holding / total_supply
```

**Score:**
- < 15%: +15 bodů (excellent)
- 15-25%: +8 bodů (acceptable)
- 25-40%: 0 bodů (suspicious)
- > 40%: -10 bodů (red flag)

---

### 2. 500+ unikátních holderů během první hodiny (+10 bodů)

**Co to znamená:** Organická virálnost — opravdu se to šíří.

```python
def count_unique_holders_first_hour(token):
    if (now() - token.launch_time) < timedelta(hours=1):
        # Token je mladší než 1h, čekej
        return None
    
    holders_at_1h = get_holders_snapshot(
        token.mint,
        timestamp=token.launch_time + timedelta(hours=1)
    )
    
    return len(holders_at_1h)
```

**Score:**
- 500+: +10 bodů
- 200-500: +5 bodů
- 100-200: 0 bodů
- < 100: -5 bodů (slabá trakce)

---

## ČERVENÉ VLAJKY (penalizace nebo auto-fail)

### 1. Sybil Pattern — Identical Amounts

**Co to je:** Mnoho wallet drží PŘESNĚ stejnou částku (typicky bundleři kupující stejně přes všechny svoje wallety).

```python
def detect_sybil_identical_amounts(token):
    holders = get_token_holders(token.mint, limit=100)
    
    # Spočítej duplikáty v částkách
    amounts = [h.balance for h in holders]
    amount_counts = Counter(amounts)
    
    # Kolik wallet má IDENTICKÝ amount?
    max_duplicates = max(amount_counts.values())
    
    if max_duplicates >= 15:
        return "SEVERE"  # 15+ wallet s identical amount = jasný sybil
    elif max_duplicates >= 8:
        return "MODERATE"
    else:
        return "CLEAN"
```

**Score:**
- CLEAN: 0 (žádná penalizace)
- MODERATE: -10 bodů
- SEVERE: -20 bodů (kandidát na auto-fail)

---

### 2. Single Funder Source — všichni z jedné peněženky

**Co to je:** Wallety holderů byly všechny financované ze stejného zdroje (jeden člověk financuje svoje sub-wallety).

```python
def detect_single_funder_pattern(token):
    holders = get_token_holders(token.mint, limit=50)
    
    funding_sources = {}
    for holder in holders:
        # Najdi první SOL transfer do této wallet (= kdo ji financoval)
        first_funder = get_first_funder(holder.address)
        funding_sources[first_funder] = funding_sources.get(first_funder, 0) + 1
    
    # Kolik wallet má STEJNÝ funder?
    max_same_funder = max(funding_sources.values())
    funder_concentration = max_same_funder / len(holders)
    
    return funder_concentration  # 0.0 - 1.0
```

**Score:**
- < 0.10 (méně než 10% holderů ze stejného zdroje): 0
- 0.10-0.25: -5 bodů
- 0.25-0.50: -15 bodů
- > 0.50: AUTO-FAIL (zjevná manipulace)

---

### 3. Fresh Wallet Cluster

**Co to je:** Většina top holderů má wallety vytvořené v posledních hodinách (= throwaway wallets pro manipulaci).

```python
def detect_fresh_wallet_cluster(token):
    holders = get_token_holders(token.mint, limit=20)
    
    fresh_count = 0
    for holder in holders:
        wallet_age = now() - get_first_transaction(holder.address).timestamp
        if wallet_age < timedelta(hours=24):
            fresh_count += 1
    
    fresh_ratio = fresh_count / len(holders)
    return fresh_ratio
```

**Score:**
- < 0.30 (méně než 30% čerstvých): 0
- 0.30-0.60: -8 bodů
- > 0.60: -15 bodů

---

### 4. Pump.fun Bundlers Detection

**Specifický problém Pump.fun:** Existují botí toolkity (Bundlebot, Bonkbot tools) co umí v jednom transactionu nakoupit přes 30+ wallet najednou.

```python
def detect_pumpfun_bundle(token):
    # První blok po vytvoření tokenu
    first_block = token.creation_block
    transactions_in_block = get_transactions_in_block(first_block)
    
    # Kolik nákupů tohoto tokenu bylo v prvním bloku?
    same_token_buys = [
        tx for tx in transactions_in_block 
        if tx.is_buy and tx.token == token.mint
    ]
    
    # Pokud 20+ nákupů v jednom bloku = bundle
    return len(same_token_buys) >= 20
```

**Akce:** Pokud detected → AUTO-FAIL (bundling = jasná manipulace).

---

## Kompletní scoring funkce

```python
def score_holder_distribution(token):
    """Vrátí 0-25 bodů NEBO -1 pro auto-fail."""
    
    # AUTO-FAIL kontroly
    if detect_pumpfun_bundle(token):
        return -1
    
    funder_concentration = detect_single_funder_pattern(token)
    if funder_concentration > 0.50:
        return -1
    
    # Počítání bodů
    score = 0
    
    # Top holder concentration
    top_10_pct = calc_top_holder_concentration(token)
    if top_10_pct < 0.15:
        score += 15
    elif top_10_pct < 0.25:
        score += 8
    elif top_10_pct > 0.40:
        score -= 10
    
    # Unique holders count (jen pokud token starší než 1h)
    holder_count = count_unique_holders_first_hour(token)
    if holder_count is not None:
        if holder_count >= 500:
            score += 10
        elif holder_count >= 200:
            score += 5
        elif holder_count < 100:
            score -= 5
    
    # Sybil detekce (identical amounts)
    sybil_severity = detect_sybil_identical_amounts(token)
    if sybil_severity == "MODERATE":
        score -= 10
    elif sybil_severity == "SEVERE":
        score -= 20
    
    # Single funder
    if 0.25 < funder_concentration <= 0.50:
        score -= 15
    elif 0.10 < funder_concentration <= 0.25:
        score -= 5
    
    # Fresh wallet cluster
    fresh_ratio = detect_fresh_wallet_cluster(token)
    if fresh_ratio > 0.60:
        score -= 15
    elif fresh_ratio > 0.30:
        score -= 8
    
    return max(0, min(25, score))
```

---

## API zdroje pro holder analýzu

| Nástroj | Co dává | Endpoint |
|---------|---------|----------|
| **Solana RPC** | Token holders list | `getProgramAccounts` (filter na mint) |
| **Birdeye API** | Holder distribution + history | `/defi/token_security` |
| **Helius API** | Enhanced holder data | `/v0/token-metadata` |
| **GMGN.ai** | Pre-computed holder analysis | `/api/v1/token/holders/{mint}` |
| **Solscan** | Detailní wallet info | `/v2.0/token/{address}/holders` |
| **DEXTools** | "Bundlers detection" | DEX bundlers tab |

---

## Praktické příklady

### Příklad 1: Healthy Distribution (+25 bodů)
```
Token: ABC (1 hodina po launchi)
- Top 10 holderů: 11.3% supply ✅
- Unique holders: 612 ✅
- Identical amounts: 2 duplicity (CLEAN) ✅
- Funder concentration: 0.04 (4%) ✅
- Fresh wallet ratio: 0.18 (18%) ✅
→ Score: 25/25
```

### Příklad 2: Sybil Attack (auto-fail)
```
Token: SCAM
- Top 10 holderů: 67% supply ❌
- Unique holders: 89
- Identical amounts: 32 walletu má přesně 1.5 SOL each (SEVERE) ❌
- Funder concentration: 0.78 (78% z jedné wallet) ❌
- Fresh wallet ratio: 0.85 (čerstvé throwaways)
→ AUTO-FAIL
```

### Příklad 3: Borderline (10/25 bodů)
```
Token: MAYBE
- Top 10 holderů: 22% (acceptable) +8
- Unique holders: 145 (pod 200) -5
- Identical amounts: 6 duplicit (CLEAN) 0
- Funder concentration: 0.12 -5
- Fresh wallet ratio: 0.25 0
→ Score: 8 - 5 - 5 = 0... lower bound = 0
```

---

## Související

- [02-dev-wallet.md](./02-dev-wallet.md) — bundling souvisí s dev wallet (creator typicky bundles)
- [04-liquidity-velocity.md](./04-liquidity-velocity.md) — distribuce + velocity dohromady = silný signál
- [05-smart-money.md](./05-smart-money.md) — smart money preferuje rozprostřené holdery
