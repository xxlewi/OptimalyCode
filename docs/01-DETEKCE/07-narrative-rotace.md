# Vrstva 7: Narrative Rotace — meta-detekce trendů

> **Token v "trendující kategorii" má 5-10× vyšší šanci uspět než token ve vyhořelé kategorii.**

**Váha v scoring: × multiplier (0.7 - 1.5)**

---

## Co je narrative

**Narrative** = tematická kategorie tokenů která je právě "in".

Kapitál se v memecoin trhu nepohybuje rovnoměrně. Přesouvá se vlnami mezi kategoriemi:

```
Kapitál hledá příští "in" tému:

   Dog memes ────► AI agenti ────► Politické ────► IP postavy ────► ?
   (BONK,WIF)     (GOAT,FART)     (TRUMP)        (POPCAT)       (next?)

  Pokaždé když narrative kulminuje, kapitál hledá další.
  Být ve správné narrativě v správný čas = klíč k velkým ziskům.
```

---

## Historický přehled narrativ (2024-2026)

### Q1 2024: Dog coins (PEAK)
**Tokens:** BONK, WIF, FLOKI, MYRO, BONE
**Charakteristika:** Klasické psí memes, navazování na Dogecoin
**Peak signs:** Saturated trend, low quality dog tokens flooding launchpads

### Q2 2024: Cat & Frog Memes
**Tokens:** POPCAT, MEW, MOG, PEPE (revival)
**Charakteristika:** Diverzifikace od psů
**Peak signs:** Quick rotation, méně sustained

### Q3 2024: AI Agents
**Tokens:** GOAT, ai16z, ELIZA, TURBO
**Charakteristika:** Tokeny "spojené" s AI agenty (často jen marketing)
**Peak signs:** Když začaly všechny tokeny říkat "AI", trend skončil

### Q4 2024: Political Memes
**Tokens:** TRUMP, MELANIA, MAGA, KAMALA
**Charakteristika:** Kolem voleb v USA
**Peak signs:** Po volbách rychle ztrácely na hodnotě

### Q1 2025: Pump.fun Daily Rotation
**Charakteristika:** Žádný dominantní narrative, denní rotace mezi tématy
**Strategie:** Sledovat KAŽDÝ DEN co je "today's narrative"

### Q2-Q3 2025: IP / Character Memes
**Tokens:** SLERF, BRETT, MOTHER, WIF (revival)
**Charakteristika:** Rozpoznatelné postavy/charaktery z internetu
**Peak signs:** Méně intensivní hype než předtím

### Q4 2025: Memecoin Cooling
**Charakteristika:** Volume -60% YoY, retail tradeři odcházejí
**Strategie:** Selektivnější přístup, méně příležitostí

### 2026 Q1-Q2: ??? (sledujeme)
**Hypotézy:**
- AI agents revival (s reálnými AI agenty, ne jen marketingem)
- Gaming tokeny
- Místní/národní memes (regional rotation)

---

## Jak detekovat aktuální hot narrative

### Metoda 1: Top Gainers Analysis

```python
def detect_current_narrative(timeframe_days=7):
    """
    Analyzuj top performery posledních 7 dní a extrahuj společné téma.
    """
    top_performers = get_top_gainers(
        days=timeframe_days,
        min_multiplier=5,
        min_market_cap=100_000,
    )
    
    # Extrahuj keywords z jmen a popisů
    keywords = []
    for token in top_performers:
        name_keywords = extract_keywords(token.name)
        desc_keywords = extract_keywords(token.description)
        keywords.extend(name_keywords + desc_keywords)
    
    # Klastruj podle témat
    themes = cluster_by_theme(keywords)
    
    return themes  # např. {"dog": 12, "ai": 8, "politics": 3}
```

---

### Metoda 2: Volume Distribution

```python
def analyze_volume_by_category(timeframe_days=7):
    """
    Kde teče nejvíc objemu?
    """
    categories = {
        "dogs": ["dog", "puppy", "shiba", "bonk", "doge"],
        "cats": ["cat", "kitten", "popcat", "meow"],
        "ai": ["ai", "agent", "robot", "neural"],
        "frogs": ["frog", "pepe", "toad"],
        "politics": ["trump", "biden", "election", "vote"],
        "ip_characters": ["slerf", "brett", "wojak"],
        "religion": ["jesus", "buddha", "god"],
        "food": ["pizza", "burger", "taco"],
    }
    
    volume_by_category = {}
    
    for category, keywords in categories.items():
        category_tokens = find_tokens_matching_keywords(keywords)
        total_volume = sum(t.volume_7d for t in category_tokens)
        volume_by_category[category] = total_volume
    
    # Sortuj podle volumu, top kategorie = aktuální narrative
    return sorted(volume_by_category.items(), key=lambda x: x[1], reverse=True)
```

---

### Metoda 3: Twitter Trending

```python
def detect_narrative_from_twitter(hours=24):
    """
    Co se trenduje na crypto Twitteru?
    """
    crypto_tweets = scrape_crypto_twitter_recent(hours=hours)
    
    # Najdi nejčastější $TICKER zmínky
    ticker_pattern = re.compile(r'\$[A-Z]{2,10}')
    all_tickers = []
    for tweet in crypto_tweets:
        all_tickers.extend(ticker_pattern.findall(tweet.text))
    
    top_tickers = Counter(all_tickers).most_common(50)
    
    # Pro top tickery zjisti jejich kategorii
    categories = {}
    for ticker, count in top_tickers:
        token = get_token_by_ticker(ticker)
        if token:
            cat = categorize_token(token)
            categories[cat] = categories.get(cat, 0) + count
    
    return categories
```

---

## Multiplier logika

```python
def calc_narrative_multiplier(token, current_narrative_state):
    """
    Vrátí multiplier pro celkový skóre tokenu (0.7 - 1.5).
    """
    token_category = categorize_token(token)
    
    # 1. Token je v aktuálně HOT narrative
    if token_category == current_narrative_state.dominant_narrative:
        return 1.5  # 50% bonus
    
    # 2. Token je v rostoucí narrative (#2-3)
    if token_category in current_narrative_state.rising_narratives:
        return 1.3
    
    # 3. Token v neutrální narrative
    if token_category in current_narrative_state.neutral_narratives:
        return 1.0
    
    # 4. Token v nedávno vyhořelé narrative (peaked, klesá)
    if token_category in current_narrative_state.fading_narratives:
        return 0.85
    
    # 5. Token v dead narrative (delší dobu mrtvá)
    if token_category in current_narrative_state.dead_narratives:
        return 0.7
    
    # 6. Brand new narrative (no data)
    return 1.0  # neutrální dokud nemáme data
```

---

## Příklady aplikace

### Příklad 1: Token v Hot Narrative
```
Aktuální dominant narrative: AI Agents (Q1 2026 hypotetický)
Token: NEURALCAT
- Kategorie: AI (matches dominant)
- On-chain skóre: 70
- Multiplier: 1.5
→ Final score: 70 × 1.5 = 105
→ STRONG BUY (rare combination)
```

### Příklad 2: Token v Dead Narrative
```
Aktuální dead narrative: Politics (post-election)
Token: TRUMP_NEW_VARIANT
- Kategorie: Politics
- On-chain skóre: 65 (slušný)
- Multiplier: 0.7
→ Final score: 65 × 0.7 = 45.5
→ WATCH only (narrative je proti)
```

### Příklad 3: Brand New Narrative
```
Token: WEATHERBOT (new "weather memes" trend?)
- Kategorie: ??? (no historical data)
- On-chain skóre: 80
- Multiplier: 1.0 (neutrální dokud necháme data)
→ Final score: 80 × 1.0 = 80
→ BUY, ale watch jak se narrative vyvíjí
```

---

## Discovery Engine — najít trend dřív než ostatní

Tohle je MEGA cenné — být ve nové narrative dřív než dav.

```python
def discover_emerging_narrative(lookback_hours=24):
    """
    Hledej kategorie kde se najednou objevuje hodně nových tokenů
    s slušným engagementem.
    """
    new_tokens = get_tokens_created_in_last(hours=lookback_hours)
    
    # Filtruj jen ty co dosáhly aspoň minimální trakce
    emerging_tokens = [
        t for t in new_tokens 
        if t.unique_holders > 50 and t.volume > 5_000
    ]
    
    # Klastruj podle témat
    theme_clusters = cluster_tokens_by_theme(emerging_tokens)
    
    # Hledej téma které:
    # 1. Má 5+ tokenů (ne jen jeden hit)
    # 2. Není v top 5 historických narrativ (= nové)
    # 3. Má rostoucí trend
    
    historical_top_5 = get_top_narratives_last_30_days()
    
    emerging = []
    for theme, tokens in theme_clusters.items():
        if len(tokens) >= 5 and theme not in historical_top_5:
            growth_rate = calc_theme_growth_rate(theme, hours=lookback_hours)
            if growth_rate > 2.0:  # 2× růst za 24h
                emerging.append({
                    "theme": theme,
                    "tokens": tokens,
                    "growth_rate": growth_rate,
                })
    
    return emerging
```

---

## Pravidla pro narrative trading

```
1. NEVYTVÁŘEJ narrative — POZORUJ.
   Když se ti zdá že "tahle kategorie bude hot", máš
   pravděpodobně pravdu pozdě (dav už si to myslí).

2. SLEDUJ co se DEJE, ne co BY MĚLO.
   Trh nemá rád logické předpovědi. Kapitál teče tam
   kde se zrovna děje hype.

3. Narrative má life cycle:
   EMERGENCE → GROWTH → PEAK → DECLINE → DEATH
   
   Být v EMERGENCE/GROWTH = max profit
   Být v PEAK = stagnace
   Být v DECLINE = ztráty
   Být v DEATH = total loss

4. Neignoruj ON-CHAIN signály jen kvůli narrative.
   I v nejhotším narrative je 95% tokenů scam.
   Narrative je multiplier, ne náhrada za detekci.

5. Diverzifikuj NAPŘÍČ narrativami.
   Pokud máš 5 pozic, ideálně ne všech 5 ve stejné narrativě.
```

---

## API zdroje pro narrative tracking

| Nástroj | Co dává | Endpoint |
|---------|---------|----------|
| **DexScreener** | Top gainers per chain | `/latest/dex/search?q={category}` |
| **GMGN.ai** | Trending tokens by theme | Web scraping |
| **Sharpe Terminal** | Memecoin tracker by narrative | sharpe.ai/memecoins |
| **Twitter (přes opt-playwright)** | Trending narratives | Custom scraper |
| **Lokální LLM** | Categorization, theme extraction | Local |
| **Birdeye** | Token categories | API |

---

## Související

- [06-social-signaly.md](./06-social-signaly.md) — social signály pomáhají detekovat emerging narratives
- [99-scoring-algoritmus.md](./99-scoring-algoritmus.md) — narrative je multiplier, aplikuje se na finální skóre
