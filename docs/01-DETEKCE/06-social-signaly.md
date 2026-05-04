# Vrstva 6: Sociální signály — TICKER VELOCITY (ne Twitter feed)

> **Klíčový rozdíl:** Většina lidí sleduje co se DNES říká na Twitteru — to je POZDĚ. My sledujeme RYCHLOST RŮSTU zmínek = předbíháme hype.

**Váha v scoring: 10 bodů (max, BONUS)**

---

## Aktuální implementace (V6 v projektu)

Plná Ticker Velocity (Twitter/X scraping) je odložená — vyžaduje stabilní opt-playwright Twitter scraper s detekcí $TICKER zmínek per čas. Místo toho V6SocialWorker používá **DexScreener API jako proxy social presence**:

| Doc spec (níže) | Aktuální implementace |
|----------------|------------------------|
| Twitter $TICKER mentions/min | DexScreener `info.socials.twitter` (existuje/neexistuje + handle validace) |
| Tier 1 KOL post detection | — (vyžaduje seznam tier 1 účtů + Twitter API) |
| Sentiment analysis | — (lokální LLM) |
| Bot ratio | — |
| Volume validator | DexScreener `volume.h24` (USD) — `Trending +2` pokud > $100K |

**Kalibrace skóre 0-10:**
- Twitter handle (validní, ne tweet URL) → +2
- Telegram link → +2
- Website → +2
- Multi-channel (≥2 ze 3) → +2
- Volume24h > $100K (trending) → +2
- DexScreener verified labels → +1

**Co tím získáme i bez Twitter scrapera:**
- Anonymous pump.fun spam typicky nemá social setup → 0-2 score (prefilter)
- Established projekty mají ≥2 channels + volume → 6-10 score
- False-positive guard: regex `^https?://(www\.)?(twitter\.com|x\.com)/(?!i/|intent/|search\?)[A-Za-z0-9_]{1,15}/?(\?.*)?$` blokuje tweet URLs maskované jako handles

**Co tím ztrácíme:**
- Skutečný velocity signál (rychlost růstu zmínek za 5 min)
- Tier 1 KOL detection
- Sentiment

V6 je tak **late presence validátor**, ne early velocity signál — zachovává váhu 10 bodů (BONUS, ne primární) protože cíl je stejný: filtrovat anonymous spam od těch, kdo si dali alespoň základní marketing setup.

---

## Proč je social signál jen BONUS

```
Časová osa hype:

T+0min     Token vytvořen
T+5min     ON-CHAIN signály (vrstvy 1-5)        ← TADY rozhodujeme
T+30min    První tweety od malých účtů
T+1h       Velké twitter accounty
T+2h       TikTok                                ← všichni už ví
```

Pokud spoléháš JEN na social signál, jsi pozdě. Ale jako VALIDÁTOR existujícího on-chain signálu je užitečný.

**Social signál = potvrzení, ne primární signál.**

---

## Co sledujeme: Ticker Velocity

**Definice:** Rychlost RŮSTU zmínek tokeneu/tickeru za poslední X minut.

```
TOKEN A (slabý social signál):
  Last 1h: 50 zmínek
  Last 5min: 8 zmínek
  Velocity: lineární, není zrychlení
  → IGNORUJ

TOKEN B (silný social signál):
  Last 1h: 50 zmínek
  Last 5min: 28 zmínek (= 56% celkového hype za poslední 5 min)
  Velocity: +500% za 5 min
  → POTVRZENÍ on-chain signálu
```

---

## Co MĚŘIT (a kde)

### 1. Twitter/X — Ticker zmínky

**Co hledat:**
- `$TICKER` zmínky (ne celé jméno tokenu)
- Originální posty (ne retweets)
- Postů od různých účtů (ne jeden účet 50× spamuje)

```python
def measure_twitter_velocity(token, windows=[5, 15, 60]):
    """
    Vrátí dict s počty zmínek v různých časových oknech.
    """
    results = {}
    
    for window_min in windows:
        mentions = search_twitter(
            query=f"${token.ticker}",
            since=now() - timedelta(minutes=window_min),
            unique_authors=True,  # ne spam jednoho účtu
            exclude_retweets=True,
        )
        results[f"{window_min}min"] = len(mentions)
    
    return results
```

---

### 2. Velocity Ratio

```python
def calc_velocity_ratio(mentions):
    """
    Velocity ratio = jak rychle hype zrychluje.
    
    > 1.0 = zrychluje
    < 1.0 = stagnuje nebo klesá
    """
    last_5min = mentions["5min"]
    last_60min = mentions["60min"]
    
    if last_60min == 0:
        return 0
    
    expected_5min_rate = last_60min / 12  # rovnoměrné rozdělení
    actual_5min_rate = last_5min
    
    return actual_5min_rate / expected_5min_rate if expected_5min_rate > 0 else 0
```

**Score thresholdy:**
- Velocity ratio > 5.0 (5× rychlejší než průměr): +10 bodů
- 3.0-5.0: +6 bodů
- 1.5-3.0: +3 body
- < 1.5: 0 bodů
- Zmínky klesají: 0 bodů (nebo -2 bodu pokud klesají RYCHLE = exit)

---

### 3. Influencer Tier Signal

**Pomalejší ale spolehlivější:** Když konkrétní vlivný účet zmíní token.

```python
def detect_influencer_mention(token):
    """
    Vrátí tier influencera který zmínil token (pokud někdo).
    """
    INFLUENCER_TIERS = {
        "tier_1": load_top_50_crypto_accounts(),     # 500k+ followers
        "tier_2": load_top_500_crypto_accounts(),    # 100-500k followers
        "tier_3": load_solana_specific_accounts(),   # 20-100k followers
    }
    
    mentions = search_twitter(f"${token.ticker}", since=now() - timedelta(hours=1))
    
    found_tiers = set()
    for mention in mentions:
        for tier, accounts in INFLUENCER_TIERS.items():
            if mention.author in accounts:
                found_tiers.add(tier)
    
    return found_tiers
```

**Score:**
- tier_1 mention: +5 bodů (ALE pozor — také zvyšuje pravděpodobnost peak)
- tier_2 mention: +3 body
- tier_3 mention: +2 body

**POZOR:** Tier 1 zmínky často znamenají PEAK, ne začátek pumpu. Pokud token má cluster signal A tier 1 mention, je možná pozdě.

---

### 4. Telegram Alpha Skupiny

Některé Telegram skupiny mají reputaci za "alpha calls" (early gem detection).

```python
def detect_alpha_call(token, monitored_groups):
    """
    Sleduje vybrané Telegram skupiny pro zmínky tokenu.
    """
    for group in monitored_groups:
        recent_messages = get_telegram_messages(
            group=group,
            since=now() - timedelta(minutes=30),
        )
        
        for msg in recent_messages:
            if token.address in msg.text or token.ticker in msg.text:
                return {
                    "group": group.name,
                    "tier": group.tier,
                    "timestamp": msg.timestamp,
                }
    
    return None
```

**Score:**
- Tier 1 alpha skupina (high accuracy track record): +5 bodů
- Tier 2: +3 body
- Tier 3 (general crypto): +1 bod

---

### 5. Sentiment Analysis (lokální LLM)

Nestačí počet zmínek — pojďme analyzovat jestli jsou pozitivní nebo negativní.

```python
def analyze_sentiment(token, mentions):
    """
    Použij lokální LLM (LM Studio / Ollama) pro sentiment analýzu.
    """
    if not mentions:
        return 0
    
    # Batch sentiment analýza
    texts = [m.text for m in mentions[:20]]  # vzorek 20 zmínek
    
    prompt = f"""
    Analyzuj sentiment těchto zpráv o crypto tokenu ${token.ticker}.
    Pro každou vrať: POSITIVE, NEGATIVE, nebo NEUTRAL.
    
    {texts}
    """
    
    sentiments = call_local_llm(prompt)
    
    positive = sum(1 for s in sentiments if s == "POSITIVE")
    negative = sum(1 for s in sentiments if s == "NEGATIVE")
    
    if len(sentiments) == 0:
        return 0
    
    sentiment_score = (positive - negative) / len(sentiments)
    return sentiment_score  # -1 to +1
```

**Score:**
- Sentiment > 0.5 (převážně pozitivní): +3 body
- Sentiment 0.0-0.5: 0
- Sentiment < 0: -3 body (panika, FUD)

---

## ČERVENÉ vlajky

### 1. Bot armády (umělý hype)

```python
def detect_bot_mentions(mentions):
    """
    Detekuj jestli zmínky pocházejí od botů.
    """
    bot_signals = 0
    
    # Signál 1: Identický text v různých postech
    text_counts = Counter(m.text for m in mentions)
    if any(count > 5 for count in text_counts.values()):
        bot_signals += 1
    
    # Signál 2: Účty vytvořené nedávno (< 7 dní)
    fresh_accounts = sum(
        1 for m in mentions 
        if (now() - m.author.created_at) < timedelta(days=7)
    )
    if fresh_accounts > len(mentions) * 0.5:
        bot_signals += 1
    
    # Signál 3: Žádné followery
    low_follower_accounts = sum(
        1 for m in mentions 
        if m.author.followers < 50
    )
    if low_follower_accounts > len(mentions) * 0.7:
        bot_signals += 1
    
    return bot_signals >= 2
```

**Akce:** Pokud bot armáda detected → -5 bodů (umělý hype, ne real demand).

---

### 2. Sponsored Posts (placený hype)

Vlivní účty někdy postupně tweetují tokeny za peníze. Detekce je těžká, ale:

```python
def is_likely_sponsored(post):
    # Disclaimer hashtags
    if any(tag in post.text for tag in ["#ad", "#sponsor", "#promo"]):
        return True
    
    # Nezvyklý pattern: account posts random crypto tokeny několikrát denně
    author_history = get_recent_posts(post.author, days=7)
    crypto_post_count = sum(1 for p in author_history if "$" in p.text)
    
    if crypto_post_count > 20:  # 20+ crypto promos za týden = pravděpodobně placené
        return True
    
    return False
```

---

## Kompletní scoring funkce

```python
def score_social_signals(token, window_minutes=5):
    """Vrátí 0-10 bodů (BONUS vrstva)."""
    
    score = 0
    
    # 1. Twitter velocity
    mentions = measure_twitter_velocity(token)
    velocity_ratio = calc_velocity_ratio(mentions)
    
    if velocity_ratio > 5.0:
        score += 10
    elif velocity_ratio > 3.0:
        score += 6
    elif velocity_ratio > 1.5:
        score += 3
    
    # 2. Influencer mention (cap na 10)
    tiers = detect_influencer_mention(token)
    influencer_bonus = 0
    if "tier_1" in tiers:
        influencer_bonus += 5
    if "tier_2" in tiers:
        influencer_bonus += 3
    if "tier_3" in tiers:
        influencer_bonus += 2
    
    score = min(10, score + influencer_bonus)
    
    # 3. Sentiment penalty
    twitter_mentions = search_twitter(f"${token.ticker}", since=now() - timedelta(minutes=30))
    sentiment = analyze_sentiment(token, twitter_mentions)
    if sentiment < 0:
        score -= 3
    
    # 4. Bot armáda penalty
    if detect_bot_mentions(twitter_mentions):
        score -= 5
    
    return max(0, min(10, score))
```

---

## API zdroje pro social signals

| Nástroj | Co dává | Náklady |
|---------|---------|---------|
| **opt-playwright** (Twitter scraping) | Real-time tweets | Free (vlastní infra) |
| **Twitter API v2** | Search, filter | $100-200/mo basic tier |
| **Telegram client** (Telethon) | Skupinový monitoring | Free |
| **TweetScout** | Twitter analytics | $50/mo |
| **GMGN.ai** | Sociální metrics integrace | Free + fees |
| **Lokální LLM** (LM Studio/Ollama) | Sentiment analysis | Free, runs locally |

---

## Strategie — KDY social signál PŘIDAT

```
Pravidla pro váhu social signálů:

1. ON-CHAIN je STRONG (skóre vrstev 1-5 > 70):
   → Social = potvrzení, +0-10 bodů
   → Pokud jsou v souladu, kup
   → Pokud social negativní, opatrnější

2. ON-CHAIN je MIXED (skóre 50-70):
   → Social = tiebreaker
   → Pozitivní social → BUY
   → Negativní social → SKIP

3. ON-CHAIN je WEAK (< 50):
   → Social IRRELEVANTNÍ
   → Nikdy nekupuj jen na social hype
```

---

## Praktické příklady

### Příklad 1: On-Chain Strong + Social Confirmation
```
Token: ROCKET
On-chain skóre: 78/90 (vrstvy 1-5)
Social:
- Velocity ratio: 4.2 (+6)
- Tier 2 influencer mention (+3)
- Sentiment: +0.6 positive
- Žádné boty
Total social: +9
→ Final score: 78 + 9 = 87 (STRONG BUY)
```

### Příklad 2: Bot Army Penalty
```
Token: FAKE
On-chain skóre: 60/90
Social:
- Velocity ratio: 8.0 (vypadá hodně)
- ALE: 78% účtů < 7 dní starých
- 89% účtů má < 50 followers
- Bot army detected (-5)
Total social: -5
→ Final score: 60 - 5 = 55 (WATCH only)
```

### Příklad 3: Sentiment FUD
```
Token: BAD_NEWS
On-chain skóre: 70/90
Social:
- Velocity ratio: 6.0 (high)
- Sentiment: -0.7 (panika, "rugged", "scam")
- High velocity ALE negative content
Total social: 10 - 3 = 7 (capped, ale s FUD warning)
→ Final score: 70 + 7 = 77, BUT WARNING flag
→ Akce: SKIP — high velocity s negativním sentimentem = lidi prodávají
```

---

## Dlouhodobá strategie: Vlastní KOL/Alpha database

Stejně jako u smart money, můžeš si stavět vlastní seznam:

```python
def discover_useful_kols(timeframe_days=30):
    """
    Najdi KOL wallety jejichž zmínky předcházely úspěšným tokenům.
    """
    successful_tokens = get_tokens_with_pump(days=timeframe_days, min_multiplier=10)
    
    early_mentioner_scores = {}
    
    for token in successful_tokens:
        # Najdi první 20 lidí co o tokenu tweetovali
        early_mentioners = get_first_n_twitter_mentions(token.ticker, n=20)
        
        for mentioner in early_mentioners:
            mention_time_offset = mentioner.timestamp - token.launch_time
            
            # Bonus pokud zmínili VČAS (před hype)
            if mention_time_offset < timedelta(minutes=30):
                early_mentioner_scores[mentioner.author] = \
                    early_mentioner_scores.get(mentioner.author, 0) + token.peak_multiplier
    
    # Top 100 mentioners → custom KOL list
    return sorted(early_mentioner_scores.items(), key=lambda x: x[1], reverse=True)[:100]
```

---

## Související

- [05-smart-money.md](./05-smart-money.md) — smart money buy + social mention v souladu = silnější signál
- [07-narrative-rotace.md](./07-narrative-rotace.md) — social signály prozradí jaká narrativa je teď hot
- [99-scoring-algoritmus.md](./99-scoring-algoritmus.md) — social je BONUS, ne primary
