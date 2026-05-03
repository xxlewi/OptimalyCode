# Vrstva 2: Dev Wallet — #1 prediktor úspěchu

> **Akademický výzkum potvrzuje:** Historie creator wallety je nejprediktivnější on-chain signál pro úspěch tokenu.

**Váha v scoring: 25 bodů (max)**
**Auto-fail trigger: serial rugger detection**

---

## Proč je dev wallet tak důležitá

Tokeny vytváří lidé. Lidé mají historii. Lidé opakují vzorce.

```
SERIAL RUGGER:
  Vytvořil 50 tokenů → 48 zemřelo do 4 hodin → 2 udělaly malý pump
  Kdo to vytvoří poznovu?
  → Zase rug pull. 95% pravděpodobnost.

ČISTÝ DEV:
  První token, organicky komunikuje, drží svou alokaci
  → Nemá historii kterou bychom obviňovali
  → Šance že to bude legit: výrazně vyšší

VERIFIKOVANÝ DEV:
  Vytvořil 3 tokeny, všechny dosáhly graduation
  → Track record úspěchu
  → Šance na úspěch nového tokenu: ~30-50% (vs baseline 1%)
```

---

## ČERVENÉ VLAJKY (auto-fail nebo penalizace)

### 1. Serial Rugger Detection

**Definice:** Wallet která vytvořila 5+ tokenů, kde >80% rychle umřelo (cena -90% do 4h).

```python
def is_serial_rugger(creator_wallet):
    tokens_created = get_tokens_created_by(creator_wallet)
    
    if len(tokens_created) < 5:
        return False  # málo dat, nemůžeme říct
    
    rugged_count = 0
    for token in tokens_created:
        peak_price = token.max_price_within_4h
        current_price = token.current_price
        
        if peak_price > 0:
            drawdown = (peak_price - current_price) / peak_price
            if drawdown > 0.90:  # -90% drawdown
                rugged_count += 1
    
    rug_rate = rugged_count / len(tokens_created)
    return rug_rate > 0.80  # 80%+ rugů = serial rugger
```

**Akce:** AUTO-FAIL. Žádné výjimky.

---

### 2. Dev Wallet už PRODÁVÁ

**Co kontrolovat:** Sleduj balance creator wallety v reálném čase.

```python
def is_dev_dumping(creator_wallet, token_mint):
    # Snapshot při launchi
    initial_balance = get_balance_at_launch(creator_wallet, token_mint)
    
    # Aktuální balance
    current_balance = get_current_balance(creator_wallet, token_mint)
    
    # Pokud ztratil >20% své pozice v prvních 10 minutách = dumping
    sold_percent = (initial_balance - current_balance) / initial_balance
    
    time_since_launch = now() - token.launch_time
    if time_since_launch < timedelta(minutes=10) and sold_percent > 0.20:
        return True  # ❌ EXIT signál
    
    return False
```

**Akce:** Pokud detekce je v T+0 až T+5min, AUTO-FAIL. Po 30 minutách už je to normální (creator může brát malý profit).

---

### 3. Bundling — koordinované buys přes 30+ peněženek

**Co to je:** Creator vytvoří token a OKAMŽITĚ ho koupí přes desítky vlastních peněženek (vypadá jako organický zájem).

**Účel bundleru:**
- Creator získá 30-50% supply za nejnižší cenu
- Vypadá to jako 50 různých kupců
- Jakmile přijdou skuteční kupci, creator postupně prodává

**Detekce:**

```python
def detect_bundling(token):
    first_buyers = get_first_n_buyers(token, n=50)
    
    # Signál 1: Příliš mnoho kupců v jediném bloku
    block_distribution = count_buyers_per_block(first_buyers)
    if max(block_distribution.values()) > 20:
        return True  # 20+ buyers v jednom bloku = bundle
    
    # Signál 2: Wallety financované ze stejného zdroje
    funding_sources = {}
    for buyer in first_buyers:
        funder = get_first_funder(buyer)
        funding_sources[funder] = funding_sources.get(funder, 0) + 1
    
    max_same_funder = max(funding_sources.values())
    if max_same_funder > 10:
        return True  # 10+ wallet ze stejného zdroje = bundle
    
    # Signál 3: Identical purchase amounts
    amounts = [b.amount for b in first_buyers]
    duplicate_count = len(amounts) - len(set(amounts))
    if duplicate_count > 15:
        return True  # 15+ peněženek koupilo IDENTICKOU částku = bundle
    
    return False
```

**Akce:** AUTO-FAIL. Bundling = jasná manipulace.

---

### 4. Suspiciously Fresh Wallet

**Co to je:** Creator wallet vytvořená méně než 1 hodinu před launchem tokenu.

**Proč nás zajímá:** Legitimní lidé používají existující peněženky. Čerstvá peněženka = creator pravděpodobně skrývá svou identitu (možná protože má historii rug pullů).

```python
def is_suspiciously_fresh(creator_wallet):
    first_tx = get_first_transaction(creator_wallet)
    age = now() - first_tx.timestamp
    
    if age < timedelta(hours=1):
        return True  # ❌ podezřele čerstvá
    
    # Doplňkový signál: žádné transakce kromě tokenu
    if get_total_tx_count(creator_wallet) < 5:
        return True  # ❌ téměř žádná aktivita = throwaway wallet
    
    return False
```

**Akce:** Penalizace -10 bodů, ale ne auto-fail (legit creators někdy taky používají čerstvé peněženky).

---

## ZELENÉ VLAJKY (bonus body)

### 1. Verified Successful Dev (+15 bodů)

```python
def is_verified_successful_dev(creator_wallet):
    tokens = get_tokens_created_by(creator_wallet)
    
    successful = 0
    for token in tokens:
        # Token "successful" = dosáhl graduation NEBO udělal 10×+
        if token.graduated or token.peak_multiplier >= 10:
            successful += 1
    
    return len(tokens) >= 3 and successful >= 2
    # Aspoň 3 tokeny, aspoň 2 úspěšné
```

**Akce:** +15 bodů (toto je SILNÝ pozitivní signál).

---

### 2. Dev Wallet Drží Svou Alokaci (+10 bodů)

**Logika:** Pokud creator NEPRODÁVÁ první 30 minut, věří v projekt.

```python
def is_dev_holding(creator_wallet, token_mint):
    initial = get_balance_at_launch(creator_wallet, token_mint)
    current_30min = get_balance_at(creator_wallet, token_mint, t=30*60)
    
    holding_ratio = current_30min / initial
    return holding_ratio >= 0.95  # drží 95%+ své pozice
```

**Akce:** +10 bodů.

---

### 3. Aktivní Komunikace v Komunitě (+5 bodů)

**Signál:** Creator wallet aktivně používá Pump.fun chat / Twitter k tokenu.

```python
def is_dev_engaged(creator_wallet, token):
    # Pump.fun chat aktivita
    chat_messages = get_pumpfun_messages(token.address, author=creator_wallet)
    
    # Twitter zmínky (pokud creator linknul Twitter)
    twitter_activity = check_twitter_activity(token.creator_twitter)
    
    return len(chat_messages) >= 5 or twitter_activity.recent_posts >= 3
```

**Akce:** +5 bodů (drobný pozitivní signál).

---

## Kompletní scoring funkce

```python
def score_dev_wallet(creator_wallet, token):
    """Vrátí 0-25 bodů NEBO -1 pro auto-fail."""
    
    # AUTO-FAIL kontroly
    if is_serial_rugger(creator_wallet):
        return -1  # disqualifikace
    
    if is_dev_dumping(creator_wallet, token.mint):
        return -1
    
    if detect_bundling(token):
        return -1
    
    # Počítání bodů
    score = 0
    
    # Pozitivní signály
    if is_verified_successful_dev(creator_wallet):
        score += 15
    elif not is_suspiciously_fresh(creator_wallet):
        score += 5  # alespoň ne čerstvá throwaway
    
    if is_dev_holding(creator_wallet, token.mint):
        score += 10
    
    if is_dev_engaged(creator_wallet, token):
        score += 5
    
    # Negativní signály (penalizace)
    if is_suspiciously_fresh(creator_wallet):
        score -= 10
    
    return max(0, min(25, score))
```

---

## API zdroje pro dev wallet analýzu

| Nástroj | Co dává | Klíčový endpoint |
|---------|---------|-----------------|
| **Solana RPC** | Transaction history, balance | `getSignaturesForAddress`, `getTokenAccountsByOwner` |
| **Solscan API** | Wallet detail, token holdings | `/v2.0/account/{address}` |
| **GMGN.ai** | Wallet klasifikace, P&L | `/api/v1/wallet_holdings/{address}` |
| **Bitquery** | GraphQL queries na historii | DEX trades, transfers |
| **Helius API** | Enhanced data | `/v0/addresses/{address}/transactions` |

---

## Příklady z reálného světa

### Příklad 1: Serial Rugger (auto-fail)
```
Creator: 7xKj...m8Pq
- Vytvořil 23 tokenů za poslední 2 týdny
- 21 z nich má aktuální cenu -98% od peaku
- Průměrná životnost tokenu: 47 minut
→ AUTO-FAIL bez ohledu na nový token
```

### Příklad 2: Verified Dev (+15)
```
Creator: 9pNm...x2Bv
- Vytvořil 4 tokeny za 6 měsíců
- 2 dosáhly graduation, 1 přežívá s $100k+ MC
- 1 selhal (ale ne rug pull - prostě bez hype)
- Wallet má historii 8 měsíců
→ Verified Successful Dev = +15 bodů
```

### Příklad 3: Bundling Detected (auto-fail)
```
Token: ABC
- První 50 nákupů v rozmezí 0.3 sekundy
- 47 z 50 wallet financováno z wallety XYZ
- Všechny nákupy přesně 0.5 SOL
→ Bundle confirmed → AUTO-FAIL
```

---

## Související

- [01-bezpecnost.md](./01-bezpecnost.md) — Vrstva 1 musí proběhnout PŘED touto vrstvou
- [03-holder-distribuce.md](./03-holder-distribuce.md) — bundling se taky projeví v holder distribuci
- [05-smart-money.md](./05-smart-money.md) — verified dev může být sledován jako smart money
