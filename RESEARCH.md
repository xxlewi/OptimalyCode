# OptimalyTrading - AI Analyzacni Platforma (Forex + Akcie)

> Datum: 2026-02-15
> Status: Vstupni analyza

---

## Vize projektu

**OptimalyTrading** je .NET analyzacni platforma pro financni trhy. Kazdy klient (trader) si definuje vlastni strategii/screen a platforma mu automaticky hleda prilezitosti.

### Co to je
- **Modulární analyzacni platforma** - ne jeden nastroj, ale system, kam se daji zapojovat ruzne screeny a strategie
- Kazdy klient ma sve screeny, alerty a watchlisty
- Platforma poskytuje data, indikatory, fundamenty, sentiment, ML - klient si sklada co potrebuje
- Vystup: "Tady jsou instrumenty, ktere prosly tvym filtrem, tady je nase analyza"

### Co to NENI
- Neni to auto-trading bot (mozna v budoucnu)
- Neni to "zbohatni rychle" nastroj
- Neni to black-box - uzivatel vidi proc platforma neco doporucuje

### Pristup k vyvoji
1. **Zacit jako osobni nastroj** - overit ze analyzy funguji, dat tomu tvar
2. **Architektura od zacatku pro vice klientu** - strategie jako pluginy, konfigurace pres data
3. **Postupne pridat multi-tenant** - kazdy klient sve screeny, svuj dashboard

### Priklad: jak to bude fungovat pro klienta

```
Klient "Adam" - strategie "Fallen Angel":
  Screen: akcie s padem >50% od 52w high + stabilizace 20+ dni
  Filtr: Debt/Equity < sektor prumer, revenue roste
  Alert: kdyz neco projde -> Telegram notifikace

Klient "Boris" - strategie "Sector Rotation":
  Screen: sektorove ETF momentum ranking
  Filtr: top 3 sektory vs bottom 3
  Alert: kdyz se zmeni poradi -> email

Klient "Cyril" - strategie "Forex Trend":
  Screen: major pary, D1 trend + H4 potvrzeni
  Filtr: ADX > 25, nad/pod 200EMA
  Alert: kdyz je shoda tech + sentiment -> Telegram
```

**Rozhodnuti:**
- **Trhy:** Forex (menove pary) + Akcie (US/EU)
- **Broker:** Interactive Brokers (IB Gateway v Dockeru)
- **Tech:** Primarni .NET, Python pro ML training
- **Pristup:** Osobni nastroj -> multi-tenant platforma

---

## 1. TRHY

### 1A. FOREX

### Proc Forex

| Vlastnost | Hodnota |
|-----------|---------|
| Denni objem | ~7.5 bilionu USD |
| Obchodni hodiny | 24/5 (nedele 22:00 - patek 22:00 UTC) |
| EU regulace | Plna (CySEC, FCA, BaFin, CNB) |
| Max paka (EU retail) | 1:30 major, 1:20 minor |
| Historicka data | Tick data 20+ let zdarma (Dukascopy od 2003) |

### Menove pary pro analyzu

#### Major pary (nejlikvidnejsi, nejnizsi spready)
| Par | Denni volatilita | Spread (ECN) | Charakteristika |
|-----|-----------------|--------------|-----------------|
| EUR/USD | 60-80 pipu (0.5-0.7%) | 0.1-0.3 pip | Nejlikvidnejsi par na svete, ~2 bil USD/den |
| GBP/USD | 80-120 pipu (0.7-1.0%) | 0.3-0.8 pip | Vyssi volatilita, reaguje na UK data |
| USD/JPY | 70-100 pipu (0.5-0.8%) | 0.2-0.5 pip | Safe-haven, korelace s US yields |
| USD/CHF | 55-75 pipu (0.5-0.7%) | 0.5-1.0 pip | Safe-haven, inverze k EUR/USD |
| AUD/USD | 60-80 pipu (0.7-0.9%) | 0.3-0.7 pip | Komoditni mena, korelace s Cinou |
| USD/CAD | 60-80 pipu (0.5-0.7%) | 0.5-1.0 pip | Korelace s ropou |
| NZD/USD | 55-75 pipu (0.7-0.9%) | 0.5-1.0 pip | Komoditni mena, carry trade |

#### Cross pary (vyssi volatilita)
| Par | Denni volatilita | Spread (ECN) | Charakteristika |
|-----|-----------------|--------------|-----------------|
| GBP/JPY | 120-180 pipu (0.8-1.2%) | 1-3 pipy | "Dragon" - extremni volatilita |
| EUR/JPY | 80-120 pipu (0.6-0.9%) | 0.5-1.5 pip | Popularne pro carry trade |
| EUR/GBP | 40-60 pipu (0.4-0.5%) | 0.3-0.8 pip | Nizka volatilita, mean reversion |
| AUD/JPY | 80-110 pipu (0.7-1.0%) | 1-2 pipy | Risk-on/risk-off indikator |

### Klicove fundamentalni faktory pro Forex

| Faktor | Vliv | Zdroj dat |
|--------|------|-----------|
| Urokove sazby (centralni banky) | Primarni driver | ECB, Fed, BoE, BoJ kalendar |
| Inflace (CPI) | Silny | FRED API, ECB SDW |
| Zamestnanost (NFP, unemployment) | Silny (USD) | BLS, FRED |
| GDP | Stredni | Eurostat, BEA |
| PMI (Purchasing Managers Index) | Stredni/Silny | ISM, Markit |
| Obchodni bilance | Stredni | Census Bureau, Eurostat |
| Geopoliticke udalosti | Nepredvidatelne | News feeds |
| Carry trade (urokovy diferencial) | Dlouhodoby | Centralni banky |

### Trading sessions a volatilita

```
UTC cas:
00:00 -------- 08:00 -------- 12:00 -------- 16:00 -------- 22:00
|--- Sydney ---|--- Tokyo ----|
                |--- London ------------------|
                              |--- New York -------------------|
                              |-- OVERLAP --|
                              (nejvyssi volatilita)
```

- **London session** (08:00-16:00 UTC): 35% denni volatility
- **London-NY overlap** (12:00-16:00 UTC): Nejvyssi volatilita, nejvic prilezitosti
- **Asian session** (00:00-08:00 UTC): Nizsi volatilita, mean reversion strategie

### 1B. AKCIE

#### Proc akcie

| Vlastnost | Hodnota |
|-----------|---------|
| Denni objem (US) | ~$500-700 miliard |
| Obchodni hodiny | 9:30-16:00 ET (15:30-22:00 CET), pre/after market 4:00-20:00 ET |
| EU regulace | SEC (US), pres IBKR plny pristup |
| Historicka data | Denni data 50+ let, minutova 10-20 let |
| Pocet instrumentu | Tisice akcii a ETF - obrovska plocha pro ML |

#### Zajimave segmenty

**Large-cap US akcie (S&P 500)**
| Akcie | Denni volatilita | Spread | Charakteristika |
|-------|-----------------|--------|-----------------|
| AAPL | 1.5-2.5% | $0.01 | Nejobchodovanejsi akcie na svete |
| MSFT | 1.5-2.5% | $0.01 | Stabilni tech leader |
| NVDA | 3-5% | $0.01-0.05 | Vysoka volatilita, AI hype |
| TSLA | 3-5% | $0.01-0.05 | Extremni volatilita, sentiment-driven |
| AMZN | 2-3% | $0.01 | E-commerce + cloud |
| META | 2-3% | $0.01 | Social media, AI investice |

**ETF indexy (nizsi volatilita, vyssi likvidita)**
| ETF | Sleduje | Denni volatilita | Spread |
|-----|---------|-----------------|--------|
| SPY | S&P 500 | 0.8-1.2% | $0.01 (~0.002%) |
| QQQ | Nasdaq 100 | 1.0-1.5% | $0.01 |
| IWM | Russell 2000 | 1.2-1.8% | $0.01 |
| EFA | MSCI EAFE (EU/Japan) | 0.8-1.2% | $0.01-0.02 |
| VGK | FTSE Europe | 0.8-1.2% | $0.02 |

**Sektorove ETF (pro rotacni strategie)**
| ETF | Sektor | Charakteristika |
|-----|--------|-----------------|
| XLK | Technology | Korelace s QQQ |
| XLF | Financials | Citlivy na urokove sazby |
| XLE | Energy | Korelace s ropou |
| XLV | Healthcare | Defenzivni |
| XLI | Industrials | Cyklicky |
| XLRE | Real Estate | Citlivy na sazby |

#### Klicove fundamentalni faktory pro akcie

| Faktor | Vliv | Zdroj dat |
|--------|------|-----------|
| Earnings (vysledky, guidance) | Primarni driver | SEC filings, earnings calendar |
| Urokove sazby (Fed) | Silny (zvlaste growth akcie) | FRED API |
| Revenue/EPS growth | Silny | Yahoo Finance, Alpha Vantage |
| P/E, P/S, EV/EBITDA | Valuacni metriky | Yahoo Finance API |
| Insider trading | Stredni | SEC EDGAR |
| Analyticke odhady (revisions) | Stredni | Zacks, IBKR Fundamentals |
| Sektor rotace | Stredni/Silny | Sektorove ETF performance |

#### Specificka pro akcie (oproti forexu)

- **Earnings season** - 4x rocne obrovska volatilita, gap risky
- **PDT rule** - $25,000 min. ucet pro day trading (4+ trades/5 dni)
- **Dividendy** - relevantni pro delsi drzeni, ex-dividend date gapy
- **Pre/After market** - nizsi likvidita, ale casto velke pohyby (earnings po zaverce)
- **Sector rotation** - penize se presouvaji mezi sektory dle cyklu
- **Short selling** - ne vsechny akcie se daji shortovat, borrow fees

#### Akcie vs Forex - srovnani

| Aspekt | Forex | Akcie |
|--------|-------|-------|
| Pocet instrumentu | ~20-30 paru | Tisice |
| Obchodni hodiny | 24/5 | ~6.5h/den |
| Volatilita | Nizsi (0.5-1.2%) | Vyssi (1-5%+) |
| Fundamentalni data | Makro (CB, CPI) | Firmenni (earnings, revenue) |
| ML training data | Mene instrumentu, dlouha historie | Hodne instrumentu, kratsi historie |
| Poplatky IBKR | 0.2 bps (~$2/trade) | $0.0035/akcie (~$0.35-3.50/trade) |
| Likvidita | Extremni | Vysoka (large-cap), nizka (small-cap) |
| Strategie | Trend/Mean rev na parech | + Sector rotation, earnings plays, factor investing |

---

## 2. INTERACTIVE BROKERS (IBKR)

### API moznosti

| API | Typ | Vhodnost pro nas |
|-----|-----|------------------|
| **TWS API** | Nativni (socket) | Hlavni - robustni, plny pristup |
| **Client Portal API** | REST | Doplnkove - moderni ale omezenejsi |
| **FIX Protocol** | FIX 4.2 | Pro instituce, neni treba |

### TWS API - detail

- **Protokol:** Socket-based, binary messages
- **SDK:** Oficialni C# (`IBApi` NuGet), Python (`ib_insync`)
- **.NET NuGet:** `IBApi` (oficialni) nebo `IBGateway` (komunitni)
- **Rate limits:** Max 50 messages/s, historicka data max 6 req/10min
- **Paper trading:** Plnohodnotny, stejne API jako live
- **Historicka data:** OHLCV data primo pres API (omezene pacing)
- **Real-time data:** Streaming pres API, vyzaduje market data subscription

### IB Gateway v Dockeru

Uz mame zkusenost s provozem IB Gateway v Docker kontejneru. Architektura:

```
Docker: IB Gateway (headless TWS)
   port 4001 (live) / 4002 (paper)
         |
         | TCP socket
         |
   Nase .NET appka (IBApi klient)
```

- Image: `ghcr.io/gnzsnz/ib-gateway` nebo `voyz/ib_gateway`
- Bezi na pozadi, nase appka se pripojuje pres socket
- Stejne API pro paper i live trading

### Poplatky

**Forex:**
| Tier (mesicni objem) | Komise | Min. na obchod |
|----------------------|--------|-----------------|
| <= $1B | 0.20 bps (0.002%) | $2.00 |
| $1B - $2B | 0.15 bps | $1.50 |

- Priklad: Trade 100,000 EUR/USD = ~$2.00 komise
- Zadne overnight swap poplatky (IBKR pouziva skutecne trzni sazby)

**US akcie (Tiered pricing):**
| Tier (mesicni objem) | Komise za akcii | Min/Max na obchod |
|----------------------|-----------------|-------------------|
| <= 300,000 ks | $0.0035 | $0.35 / 1% hodnoty |
| 300K - 3M ks | $0.0020 | $0.35 / 1% hodnoty |
| 3M - 20M ks | $0.0015 | $0.35 / 1% hodnoty |

- Priklad: 100x AAPL ($240) = $0.35 komise (= 0.0015% !)
- Zadne poplatky za neaktivitu

### Co potrebujeme od IBKR

1. **Paper trading ucet** - testovani bez rizika
2. **IB Gateway v Dockeru** - bezici na serveru, nase appka se pripoji
3. **Market data subscriptions:**
   - Forex (Ideal Pro): ~$10/mesic
   - US akcie (NYSE/NASDAQ): ~$4.50/mesic (delayed zdarma, real-time placene)
4. **Historicka data** - pres API + Dukascopy (forex) + Yahoo Finance (akcie)

### .NET integrace

```
IBApi NuGet package
  |
  +-- EClientSocket (pripojeni k TWS/Gateway)
  +-- EWrapper (callbacky - market data, order status, atd.)
  +-- Contract (definice instrumentu - par, burza)
  +-- Order (typy objednavek)
  +-- HistoricalData (OHLCV bary)
```

---

## 3. ANALYTICKE MODULY A STRATEGIE

### Jak to funguje

Platforma ma dve vrstvy:

1. **Analyticke moduly** (spolecne) - technicka analyza, fundamenty, sentiment, ML
   - Tyto moduly bezi pro vsechny, pocitaji indikatory a skore
   - Kazdy klient je muze pouzit ve svem screenu

2. **Klientske strategie/screeny** (konfigurovatelne) - kazdy klient si definuje:
   - Ktere instrumenty sledovat (watchlist)
   - Jake podminky musi byt splneny (filtr)
   - Jak kombinovat vysledky modulu
   - Kdy a jak dostat alert

```
Spolecna vrstva (bezi pro vsechny):
  [Technicka analyza] [Fundamenty] [Sentiment] [ML modely] [Korelace]
        |                  |            |           |            |
        v                  v            v           v            v
  ===================================================================
  =              STRATEGY ENGINE (per klient)                       =
  ===================================================================
        |                           |                       |
  Klient A:                   Klient B:                Klient C:
  "Fallen Angel"              "Sector Rotation"        "Forex Trend"
  filtr + alert               filtr + alert            filtr + alert
```

### Spolecne analyticke moduly

### 3.1 Technicka analyza (rule-based)

Zakladni modul - klasicke indikatory jako features pro dalsi analyzu.

**Trend indikatory:**
- SMA/EMA (20, 50, 200) - smer trendu, golden/death cross
- MACD (12, 26, 9) - momentum a smer
- ADX (14) - sila trendu (ADX > 25 = silny trend)
- Ichimoku Cloud - komplexni trend system

**Momentum indikatory:**
- RSI (14) - prekoupeno/preprodano (>70 / <30)
- Stochastic (14, 3, 3) - rychly momentum
- CCI (20) - odchylka od prumerne ceny
- Williams %R - rychly oscilator

**Volatilita:**
- Bollinger Bands (20, 2) - volatilni kanaly
- ATR (14) - prumerna denni volatilita (pro stop-loss sizing)
- Keltner Channels - alternativa k BB

**Objem/Market structure:**
- Support/Resistance detection (pivot points, fraktaly)
- Price action patterny (pin bar, engulfing, inside bar)

### 3.2 Multi-Timeframe analyza

Hierarchicky pristup - vyssi TF urcuje smer, nizsi TF urcuje vstup:

```
Denni (D1):   Urcuje hlavni BIAS (long/short/neutral)
              ADX, 200 EMA, MACD
                    |
4-Hodinovy (H4):  Potvrzuje smer, hleda setup
                   RSI, Bollinger Bands, S/R
                    |
1-Hodinovy (H1):  Presny timing vstupu
                   Price action, Stochastic
```

### 3.3 Korelacni analyza

**Forex korelace:**
| Korelace | Pary | Vyuziti |
|----------|------|---------|
| Silna pozitivni | EUR/USD vs GBP/USD | Potvrzeni smeru |
| Silna negativni | EUR/USD vs USD/CHF | Potvrzeni smeru (inverze) |
| Stredni | AUD/USD vs NZD/USD | Pairs divergence signal |
| Risk sentiment | AUD/JPY jako indikator | Risk-on/risk-off filter |

**Cross-asset korelace (Forex <-> Akcie):**
| Korelace | Instrumenty | Vyuziti |
|----------|-------------|---------|
| USD index vs akcie | DXY vs SPY | Silny USD = tlak na akcie |
| Risk-on korelace | AUD/JPY vs SPY | Oba rostou pri risk-on |
| Sektor vs mena | XLE (energy) vs USD/CAD | Oba reaguji na ropu |
| Safe-haven | USD/JPY vs VIX | JPY posiluje pri rustu VIX |
| Komoditni meny | AUD/USD vs mining stocks | Korelace pres komodity |

**Akciove korelace:**
| Korelace | Instrumenty | Vyuziti |
|----------|-------------|---------|
| Index vs sektor | SPY vs sektorove ETF | Sector rotation detekce |
| Mega-cap vliv | AAPL/MSFT vs QQQ | Vedouci akcie tahnou index |
| Volatilita | VIX vs SPY (inverzni) | Fear gauge, timing |
| Bonds vs akcie | TLT vs SPY | Risk-on/risk-off rezim |

### 3.4 Fundamentalni analyza

#### 3.4.1 Makro fundamenty (Forex + celkovy trh)

- **Centralni banky:** Urokove rozhodnuti, Forward guidance
- **Ekonomicky kalendar:** NFP, CPI, GDP, PMI - high impact udalosti
- **Yield curve:** Diferencial mezi 2Y a 10Y bondy (USD, EUR, GBP)
- **COT report:** Pozice velkych hracu (Commitments of Traders, CFTC)
- **VIX (Fear Index):** Meri ocekavanou volatilitu S&P 500

#### 3.4.2 Akciove fundamenty

**Earnings analyza:**
- Sledovani earnings kalendare (pred/po zaverce)
- EPS surprise (skutecny vs ocekavany) - historicky silny prediktor
- Revenue surprise a guidance zmeny
- Earnings whisper numbers

**Valuacni metriky:**
- P/E ratio vs sektorovy prumer vs historicky prumer
- PEG ratio (P/E / earnings growth rate)
- P/S, EV/EBITDA pro tech akcie
- Free Cash Flow yield

**Sector rotation model:**
```
Ekonomicky cyklus -> Preferovany sektor:

Expanze:     Technology (XLK), Consumer Discretionary (XLY)
Peak:        Energy (XLE), Materials (XLB)
Kontrakce:   Healthcare (XLV), Utilities (XLU), Consumer Staples (XLP)
Recovery:    Financials (XLF), Industrials (XLI)
```
- Sledovani relativni sily sektoru (ETF performance vs SPY)
- Detekce rotace pomoci momentum rankings

**Insider trading & institucionalni data:**
- SEC Form 4 filings (insider buy/sell)
- 13F filings (velci investori - ctvrtletne)
- Short interest zmeny

### 3.5 Sentiment analyza (AI/NLP)

- **FinBERT** na financni zpravy
- **LLM (Claude API)** pro hlubsi analyzu - souhrn denni situace, rizika
- **Vystup:** Sentiment score (-1 az +1) pro kazdy instrument

**Zdroje pro Forex:**
- ForexFactory, FXStreet - forex-specificke zpravy a kalendar
- Reuters, Bloomberg headlines - makro zpravy

**Zdroje pro Akcie:**
- SEC EDGAR filings - 10-K, 10-Q, 8-K (earnings, rizika)
- Earnings call transkripty - management sentiment, guidance tone
- Analyst reports/upgrades/downgrades
- Reddit (r/wallstreetbets, r/stocks) - retail sentiment
- StockTwits - socialni sentiment per ticker
- News aggregatory (Benzinga, Seeking Alpha headlines)

**Pristup:**
1. FinBERT pro rychly scoring headlines (-1 az +1)
2. Claude API pro hlubsi analyzu earnings call transkriptu a SEC filings
3. Agregace sentimentu per instrument s vahou podle zdroje

### 3.6 ML Model - signal prediction

Gradient boosted model (LightGBM/XGBoost) ktery kombinuje vsechny features. Zvlast model pro forex a zvlast pro akcie (rozdilne features).

**Spolecne features (forex i akcie):**
- Technicke indikatory z vice TF (D1, H4, H1)
- Korelacni metriky (intra-asset + cross-asset)
- Makro fundamenty (urokove sazby, CPI, PMI)
- Sentiment score (FinBERT)
- Volatilita (ATR, Bollinger width, VIX)
- Cas/den features (den v tydnu, hodina, pred/po zavreni)

**Forex-specificke features:**
- Session time (London, NY, Asian overlap)
- Carry trade diferencial (urokovy spread)
- COT data (net pozice commercials/speculators)
- DXY (USD index) momentum

**Akciove features:**
- Earnings surprise (posledni ctvrtleti)
- Dny do/od earnings
- P/E vs sektorovy median
- Relative strength vs SPY (20d, 60d)
- Short interest ratio
- Sektorovy momentum ranking
- Insider buy/sell ratio (posledni 3 mesice)
- Options implied volatility vs realized

**Vystup:**
- Predikce smeru (Long / Short / Neutral) s confidence %
- Doporuceny stop-loss a take-profit (na zaklade ATR)
- Predpokladany cas drzeni (scalp / intraday / swing)

**Validace:**
- Walk-forward (rolling 1 rok train, 3 mesice test)
- Purged cross-validation (mlfinlab)
- Deflated Sharpe Ratio
- Pro akcie: testovat na out-of-sample tickerech (ne jen out-of-sample cas)

### 3.7 Celkovy vysledek analyzy

Vsechny moduly se sbiraji do jednoho prehledu. Zvlast sekce pro forex a akcie:

```
OPTIMALY TRADING - Research Report
====================================
Datum: 2026-02-15 14:30 UTC (London-NY overlap)
Trzni rezim: RISK-ON (VIX: 14.2, SPY +0.8%, DXY -0.3%)

=== FOREX ===

EUR/USD  | LONG  | Confidence: 72% | Entry: 1.0850 | SL: 1.0810 | TP: 1.0920
         | Technicka: LONG (ADX 32, nad 200EMA, MACD bullish)
         | Fundamental: Neutral (ECB hawkish, ale silna US data)
         | Sentiment: Mirne pozitivni (+0.3)
         | ML Model: LONG (68% confidence)

GBP/USD  | SHORT | Confidence: 61% | Entry: 1.2650 | SL: 1.2700 | TP: 1.2560
         | Technicka: SHORT (pod 50EMA, RSI klesajici)
         | Fundamental: SHORT (BoE dovish, slaba UK data)
         | Sentiment: Negativni (-0.4)
         | ML Model: SHORT (55% confidence)

USD/JPY  | NEUTRAL | Confidence: 45% | Zadna akce
         | Technicka: Konsolidace (ADX 18, BB squeeze)

... (vsechny sledovane pary)

=== AKCIE - TOP PRILEZITOSTI ===

NVDA     | LONG  | Confidence: 78% | Entry: $890 | SL: $865 | TP: $940
         | Technicka: LONG (breakout nad 200EMA, RSI 62, objem +150%)
         | Fundamental: Silny (EPS beat +22%, revenue guidance up)
         | Sentiment: Velmi pozitivni (+0.7, AI capex hype)
         | ML Model: LONG (74% confidence)
         | Pozn: 15 dni po earnings, momentum pokracuje

AAPL     | SHORT | Confidence: 58% | Entry: $238 | SL: $244 | TP: $225
         | Technicka: SHORT (pod 50EMA, MACD bearish cross)
         | Fundamental: Neutral (P/E 32 vs prumer 28, revenue flat)
         | Sentiment: Mirne negativni (-0.2, China obavy)
         | ML Model: SHORT (54% confidence)

=== SEKTOROVA ROTACE ===
Silne sektory: XLK (+2.1%), XLC (+1.8%)
Slabe sektory: XLE (-1.5%), XLRE (-1.2%)
Rotace signal: Technology momentum pokracuje, Energy slabne

=== UPOZORNENI ===
- ZITRA 14:30 CET: US CPI data (high impact - forex + akcie)
- PRISTI TYDEN: AAPL earnings (po zaverce 20.2.)
- Fed meeting za 12 dni - trh ceni 70% bez zmeny
```

### 3.8 Priklady klientskych strategii

Kazda strategie je konfigurovatelna - klient si urci parametry, watchlist a alerty.

#### Strategie: "Fallen Angel" (deep value bounce)

Inspirace od kolegy. Hledame akcie, ktere strmym padem ztratily 40-80%, ale firma je fundamentalne zdrava.

```
SCREEN:
  1. Pokles od 52-week high > 50%
  2. Posledních 20+ dni: ATR klesá (stabilizace, ne dalsi pad)
  3. Objem: stabilni nebo mirne rostouci (nekdo akumuluje)
  4. RSI divergence (cena stagnuje, RSI roste = sila se vraci)

FUNDAMENTALNI FILTR (kdo projde screenem):
  - Debt/Equity < sektorovy prumer
  - Revenue stale roste nebo je stabilni
  - Free Cash Flow pozitivni
  - Duvod padu: docasny (earnings miss, sektor rotace)
    NE strukturalni (fraud, ztrata trhu, regulace)

ALERT: Telegram/email kdyz nova akcie projde screenem

OCEKAVANI:
  - Realisticky: +50% az +150% recovery za 1-2 roky
  - Outliery (Netflix, Meta): +400-800%, ale vzacne
  - RIZIKO: survivorship bias - za kazdy Netflix je 10 firem co sly na nulu
```

#### Strategie: "Sector Rotation"

Sledovani rotace penez mezi sektory.

```
SCREEN:
  1. Ranking sektorovych ETF dle 1M/3M momentum vs SPY
  2. Detekce zmeny poradi (top 3 vs bottom 3)
  3. Volume confirmation - roste objem v silnych sektorech?

SIGNAL:
  - LONG: top 2-3 sektory s rostoucim momentem
  - SHORT/AVOID: bottom 2-3 sektory se zhoršujícím se momentem
  - REBALANCE: kdyz se zmeni poradi

ALERT: Tydenne prehled sektoroveho rankingu
```

#### Strategie: "Forex Trend Following"

Klasicky forex trend trading s multi-timeframe potvrzenim.

```
SCREEN:
  1. D1: ADX > 25, cena nad/pod 200 EMA = bias
  2. H4: RSI potvrzuje smer, MACD souhlasi
  3. H1: Price action entry (pin bar, engulfing)
  4. Sentiment score souhlasi s technikals

SIGNAL:
  - LONG/SHORT kdyz se vsechny TF + sentiment shodnou
  - Confidence = vaha dle poctu shodujicich se modulu

ALERT: Real-time pri silnem signalu (confidence > 65%)
```

---

## 4. TECH STACK

### Rozhodnuti

| Oblast | Technologie | Duvod |
|--------|-------------|-------|
| **Hlavni jazyk** | C# / .NET 8+ | Primarni stack, typovy system, vykon |
| **ML training** | Python | Ekosystem (LightGBM, PyTorch, FinBERT) |
| **Propojeni C# <-> Python** | ONNX Runtime | Trenuj v Pythonu, inferuj v C# |
| **Broker API** | IBApi (oficialni C# NuGet) | Primo od IBKR |
| **Databaze** | PostgreSQL + TimescaleDB | Cenova data (time-series) + relacni |
| **Cache** | Redis | Real-time ceny, pub/sub |
| **UI/Dashboard** | ASP.NET Core + SignalR | Real-time webovy dashboard |
| **Monitoring** | Serilog + Grafana | Logy a metriky |
| **Deployment** | Docker Compose | Jednoduchy, reprodukovatelny |

### Architektura

```
OptimalyTrading.sln
|
+-- src/
|   +-- OptimalyTrading.Domain/           Entities, value objects, interfaces
|   |   +-- Models/                        Instrument, Candle, Signal, Client, atd.
|   |   +-- Interfaces/                    IAnalyzer, IScreenStrategy, IAlertSender
|   |   +-- Enums/                         MarketType, SignalDirection, AlertType
|   |
|   +-- OptimalyTrading.Infrastructure/    External integrace
|   |   +-- Ibkr/                          IBKR TWS API klient
|   |   +-- DataSources/                   Yahoo Finance, SEC EDGAR, FRED, Dukascopy
|   |   +-- Persistence/                   EF Core, TimescaleDB repozitare
|   |   +-- Redis/                         Cache, pub/sub
|   |   +-- Notifications/                 Telegram, Email
|   |
|   +-- OptimalyTrading.Analysis/          Spolecne analyticke moduly
|   |   +-- Technical/                     Technicke indikatory (SMA, RSI, MACD...)
|   |   +-- Correlation/                   Korelacni analyza (forex, akcie, cross)
|   |   +-- Fundamental/                   Makro data + akciove fundamenty
|   |   +-- Sentiment/                     NLP sentiment (ONNX FinBERT, Claude API)
|   |   +-- ML/                            ML model inference (ONNX Runtime)
|   |   +-- MultiTimeframe/               MTF analyza
|   |
|   +-- OptimalyTrading.Strategy/          Strategy engine (per klient)
|   |   +-- Engine/                         StrategyEngine - orchestrace
|   |   +-- Screens/                        Zakladni screen implementace
|   |   |   +-- FallenAngelScreen.cs        Hledani deep value bounce
|   |   |   +-- SectorRotationScreen.cs     Sektorova rotace
|   |   |   +-- ForexTrendScreen.cs         Forex trend following
|   |   +-- Configuration/                 Definice strategii (JSON/DB)
|   |   +-- Scoring/                        Kombinovani vysledku modulu
|   |
|   +-- OptimalyTrading.Api/              ASP.NET Core Web API
|   |   +-- Hubs/                          SignalR huby (real-time dashboard)
|   |   +-- Controllers/                   REST endpointy (strategie, alerty, data)
|   |   +-- Auth/                          Autentizace klientu
|   |
|   +-- OptimalyTrading.Worker/           Background service
|       +-- MarketDataCollector.cs         Sbirani dat z IBKR + externich zdroju
|       +-- AnalysisScheduler.cs           Periodicky spousteni spolecnych modulu
|       +-- StrategyRunner.cs              Spousteni klientskych strategii
|       +-- AlertService.cs                Notifikace (Telegram/email)
|
+-- ml/                                    Python ML
|   +-- training/                          Trenovani modelu
|   +-- notebooks/                         Jupyter analyzy
|   +-- models/                            Exportovane ONNX modely
|
+-- tests/
|   +-- OptimalyTrading.Tests/
|
+-- docker-compose.yml
```

**Klicovy novy projekt: `OptimalyTrading.Strategy`**
- Obsahuje strategy engine ktery pro kazdeho klienta spousti jeho screeny
- Screen = implementace `IScreenStrategy` - ma metodu `Evaluate(instruments, analysisResults)`
- Konfigurace strategii muze byt v DB nebo JSON (parametry screenu, watchlist, alert nastaveni)
- Zatim jeden uzivatel, ale architektura pocita s vice klienty

### Datovy tok

```
1. SBIRANI DAT
   IBKR TWS API -------> MarketDataCollector (C# Worker)
   Yahoo Finance ------->      |
   FRED API ------------>      |
   SEC EDGAR ----------->      |
                       +-------+-------+
                       |               |
                 Redis Cache      TimescaleDB
                 (latest tick)    (historicke bary, fundamenty)

2. SPOLECNA ANALYZA (periodicky)
   AnalysisScheduler
       |
       +-> TechnicalAnalyzer     (indikatory pro vsechny instrumenty)
       +-> CorrelationAnalyzer   (korelacni matice)
       +-> FundamentalAnalyzer   (makro + akciove fundamenty)
       +-> SentimentAnalyzer     (FinBERT + Claude API)
       +-> MLSignalPredictor     (ONNX modely)
       |
       v
   AnalysisResults (ulozene v Redis/DB)

3. KLIENTSKE STRATEGIE (po dokonceni analyzy)
   StrategyRunner
       |
       +-> Pro kazdeho klienta:
       |     Nacti jeho strategii/screen
       |     Aplikuj na AnalysisResults
       |     Vyfiltruj instrumenty co prosly
       |     Vygeneruj signal + report
       |
       v
   Redis Pub/Sub -> SignalR Hub -> Dashboard (per klient)
                 -> AlertService -> Telegram/Email (per klient)

4. ML TRAINING (offline)
   TimescaleDB -> Parquet export -> Python training -> ONNX model
```

### Klicove .NET knihovny

| NuGet | Ucel |
|-------|------|
| `IBApi` | IBKR TWS API |
| `Microsoft.ML.OnnxRuntime` | ML model inference |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | PostgreSQL/TimescaleDB |
| `StackExchange.Redis` | Redis klient |
| `Microsoft.AspNetCore.SignalR` | Real-time dashboard |
| `Serilog` + `Serilog.Sinks.Grafana.Loki` | Strukturovane logovani |
| `Polly` | Retry/resilience pro API volani |
| `Quartz.NET` | Scheduling analyzy |
| `Telegram.Bot` | Notifikace |

### Python ML knihovny

| Knihovna | Ucel |
|---------|------|
| `lightgbm` / `xgboost` | Hlavni ML modely |
| `scikit-learn` | Feature selection, preprocessing |
| `pandas-ta` / `ta-lib` | Technicke indikatory (pro training) |
| `onnx` + `skl2onnx` / `onnxmltools` | Export do ONNX |
| `mlflow` | Experiment tracking |
| `transformers` + `finbert` | Sentiment analyza |
| `polars` | Rychla manipulace s daty |

### Frontend technologie

| Technologie | Ucel |
|-------------|------|
| **ASP.NET Core Razor Pages / Blazor** | Hlavni web framework |
| **SignalR** | Real-time updaty (ceny, alerty, signaly) |
| **Lightweight Charts** (TradingView) | Cenove grafy (open-source, JS) |
| **Plotly.js** nebo **D3.js** | Heatmapy, treemapy, korelacni matice |
| **Bootstrap / Tailwind** | Responsivni layout |

---

## 5. UI / DASHBOARD

### Prehled stranek

| Stranka | Ucel |
|---------|------|
| **Dashboard** | Hlavni prehled - trzni rezim, aktivni alerty, dnesni signaly, udalosti |
| **Moje Screeny** | Vysledky klientovych strategii, historie uspesnosti |
| **Detail instrumentu** | Vse o jednom tickeru - graf, moduly, skore, fundamenty |
| **Market Overview** | Celkovy prehled trhu - korelace, sila men, sektory, VIX |
| **Konfigurace** | Nastaveni screenu, parametru, watchlistu, alertu |
| **Historie** | Historicke signaly a jejich uspesnost (backtest) |

### 5.1 Dashboard (hlavni stranka)

Rychly prehled "co se deje ted" - prvni vec co klient vidi po prihlaseni.

```
+------------------------------------------------------------------+
| OPTIMALY TRADING                        Adam | Nastaveni | Logout |
+------------------------------------------------------------------+
|                                                                    |
| TRZNI REZIM: RISK-ON    VIX: 14.2    SPY: +0.8%    DXY: -0.3%   |
|                                                                    |
+------------------+-------------------+----------------------------+
| AKTIVNI ALERTY   | DNESNI SIGNALY    | SEKTOROVA MAPA            |
| [!] NFLX prosel  | EUR/USD LONG 72%  |  XLK ██████ +2.1%        |
|     Fallen Angel  | NVDA LONG 78%     |  XLC █████  +1.8%        |
| [!] CPI data za  | GBP/USD SHORT 61% |  XLF ████   +0.9%        |
|     2 hodiny      |                   |  ...                      |
|                   |                   |  XLE ██     -1.5%         |
+------------------+-------------------+----------------------------+
| NADCHAZEJICI UDALOSTI                                              |
| Dnes 14:30  US CPI (high impact)     | forex + akcie             |
| 20.2.       AAPL earnings po zaverce | akcie                     |
| 27.2.       Fed meeting              | forex + akcie             |
+------------------------------------------------------------------+
```

Klicove prvky:
- **Trzni rezim** (risk-on/risk-off/neutral) - na zaklade VIX, SPY, DXY
- **Aktivni alerty** - co noveho nasly screeny
- **Dnesni signaly** - nejlepsi prilezitosti dnes dle strategii
- **Sektorova mapa** - rychly prehled silu sektoru
- **Nadchazejici udalosti** - ekonomicky kalendar, earnings

### 5.2 Moje Screeny (vysledky strategii)

Klient vidi co jeho screen nasel. Kazdy screen ma svuj tab.

```
+------------------------------------------------------------------+
| MOJE SCREENY                                                       |
+------------------------------------------------------------------+
| [Fallen Angel] [Forex Trend] [+ Pridat screen]                    |
+------------------------------------------------------------------+
|                                                                    |
| FALLEN ANGEL - aktivni hity (3)                   Posledni: dnes  |
|                                                                    |
| +--------------------------------------------------------------+ |
| | NFLX | Netflix         | -62% od high | Stabilizace: 23 dni  | |
| |      | D/E: 0.8 (sekt. 1.2) | Revenue: +12% | FCF: +$1.2B  | |
| |      | RSI divergence: ANO  | Volume trend: rostouci          | |
| |      | [Detail] [Pridat do watchlistu] [Ignorovat]             | |
| +--------------------------------------------------------------+ |
| | PYPL | PayPal          | -71% od high | Stabilizace: 35 dni  | |
| |      | D/E: 0.4 (sekt. 1.2) | Revenue: +8%  | FCF: +$4.8B  | |
| |      | RSI divergence: ANO  | Volume trend: stabilni          | |
| |      | [Detail] [Pridat do watchlistu] [Ignorovat]             | |
| +--------------------------------------------------------------+ |
|                                                                    |
| HISTORIE (co screen nasel za poslednich 12 mesicu):                |
| META  -77% -> recovery +340%  ✓ USPECH                           |
| WISH  -89% -> dalsi pad -40%  ✗ NEUSPECH (slabe fundamenty)      |
| Hit rate: 4/7 (57%)  |  Prumerny return: +85%                    |
+------------------------------------------------------------------+
```

Klicove prvky:
- **Taby** pro kazdy screen/strategii klienta
- **Aktivni hity** - instrumenty co prave prosly filtrem
- **Akce** - detail, pridat do watchlistu, ignorovat
- **Historie** - jak screen fungoval v minulosti (hit rate, prumerny return)

### 5.3 Detail instrumentu

Po kliknuti na ticker - vsechno na jednom miste.

```
+------------------------------------------------------------------+
| NVDA - NVIDIA Corp                          $890.50  +2.3% dnes  |
+------------------------------------------------------------------+
| [Graf] [Fundamenty] [Sentiment] [ML Model] [Alerty]              |
+------------------------------------------------------------------+
|                                                                    |
| GRAF (interaktivni, s indikatory)                                  |
| +--------------------------------------------------------------+ |
| |  ████                                                 ████   | |
| | █    █      ████                                    ██    █  | |
| |       ██  ██    █                               ████       █ | |
| |         ██       ██                          ███             | |
| |                    ████████████████████████  200EMA -------- | |
| | SMA50 --------    RSI: 62   MACD: bullish   ADX: 38        | |
| +--------------------------------------------------------------+ |
|                                                                    |
| ANALYZA MODULU:                                                    |
| Technicka:    LONG  (ADX 38, nad 200EMA, MACD bullish cross)      |
| Fundamental:  SILNY (EPS beat +22%, P/E 45 vs sekt. 38)          |
| Sentiment:    +0.7  (AI capex hype, pozitivni analyst revisions)  |
| ML Model:     LONG  74% confidence                                |
| Korelace:     QQQ +0.92, SOX +0.88                               |
|                                                                    |
| CELKOVE: LONG | Confidence: 78% | SL: $865 | TP: $940           |
+------------------------------------------------------------------+
```

Taby:
- **Graf** - interaktivni s prepinacim TF (1H/4H/D1/W1), indikatory on/off
- **Fundamenty** - P/E, earnings historie, revenue, D/E, FCF, insider trades
- **Sentiment** - zdroje, skore, posledni zpravy, analyst ratings
- **ML Model** - confidence, top features co ovlivnily predikci
- **Alerty** - nastavit alert na tento instrument

### 5.4 Market Overview

Celkovy prehled - "co se deje na trzich".

```
+------------------------------------------------------------------+
| MARKET OVERVIEW                                                    |
+------------------------------------------------------------------+
|                                                                    |
| FOREX                          | US AKCIE                         |
| EUR/USD 1.0850 +0.3%          | SPY   $520  +0.8%               |
| GBP/USD 1.2650 -0.2%          | QQQ   $440  +1.2%               |
| USD/JPY 149.50 +0.1%          | IWM   $205  +0.5%               |
|                                |                                  |
| CURRENCY STRENGTH METER:       | VIX: 14.2  Trend: klesajici    |
| USD ████████ +0.3%            | Put/Call: 0.82 (neutral)        |
| EUR ██████   +0.1%            |                                  |
| GBP ████     -0.2%            | SEKTORY (treemap):              |
| JPY ███      -0.3%            | [interaktivni vizualizace]       |
|                                |                                  |
| KORELACNI MATICE (heatmapa)    | EARNINGS KALENDAR:              |
| [interaktivni tabulka]         | Dnes: X, Y, Z                   |
|                                | Zitra: A, B, C                  |
+------------------------------------------------------------------+
```

Klicove prvky:
- **Forex panel** - major pary s denni zmenou, currency strength meter
- **Akciovy panel** - indexy, VIX, put/call ratio
- **Sektorova treemapa** - vizualne velikosti a barvy dle performance
- **Korelacni heatmapa** - interaktivni matice korelaci
- **Earnings kalendar** - kdo reportuje dnes/tento tyden

### 5.5 Konfigurace screenu

Kde si klient nastavuje svou strategii - formular s parametry.

```
+------------------------------------------------------------------+
| KONFIGURACE: Fallen Angel                              [Ulozit]   |
+------------------------------------------------------------------+
|                                                                    |
| WATCHLIST:  ○ S&P 500  ○ Russell 2000  ● Vlastni seznam          |
|                                                                    |
| TECHNICKY FILTR:                                                   |
| Pokles od 52w high:   [50]% az [80]%                              |
| Min. stabilizace:     [20] dni                                     |
| ATR trend:            [klesajici]  (dropdown)                     |
| RSI divergence:       [✓] vyzadovat                               |
|                                                                    |
| FUNDAMENTALNI FILTR:                                               |
| Max Debt/Equity:      [sektorovy prumer] (dropdown)               |
| Revenue trend:        [rostouci nebo stabilni]                     |
| Free Cash Flow:       [pozitivni]                                  |
|                                                                    |
| ALERTY:                                                            |
| Telegram:             [✓]  Chat ID: [123456789]                   |
| Email:                [✓]  [adam@example.com]                      |
| Dashboard:            [✓]                                          |
|                                                                    |
| FREKVENCE SCREENU:    [Denne] (dropdown: hodine/denne/tydenne)    |
+------------------------------------------------------------------+
```

Klicove prvky:
- **Watchlist** - predvoleny (index) nebo vlastni seznam tickeru
- **Parametry screenu** - specificke pro dany typ strategie
- **Fundamentalni filtr** - zapnout/vypnout, nastavit prahy
- **Alert nastaveni** - kanal (Telegram/email/dashboard), frekvence
- **Frekvence screenu** - jak casto se ma screen spoustet

---

## 6. ZDROJE DAT

### Historicka data (pro backtesting a ML training)

**Forex:**
| Zdroj | Data | Format | Cena |
|-------|------|--------|------|
| **Dukascopy** | Forex tick data od 2003 | CSV | Zdarma |
| **IBKR API** | OHLCV bary (1min-1month) | API | Zdarma s uctem |
| **ForexFactory** | Ekonomicky kalendar | Scraping | Zdarma |
| **CFTC COT** | Pozice velkych hracu | CSV | Zdarma |

**Akcie:**
| Zdroj | Data | Format | Cena |
|-------|------|--------|------|
| **Yahoo Finance** (`yfinance`) | OHLCV denni/minutova, fundamenty | Python API | Zdarma |
| **Alpha Vantage** | OHLCV, technicke indikatory, earnings | REST API | Zdarma (5 req/min) / $50/mes |
| **IBKR API** | OHLCV bary, fundamentalni data | API | Zdarma s uctem |
| **SEC EDGAR** | 10-K, 10-Q, 8-K, insider trades (Form 4), 13F | REST API | Zdarma |
| **Earnings Whispers** | Earnings kalendar, odhady | Scraping | Zdarma |

**Makro data (spolecne):**
| Zdroj | Data | Format | Cena |
|-------|------|--------|------|
| **FRED** | Urokove sazby, CPI, GDP, VIX, yield curve | API/CSV | Zdarma |
| **CBOE** | VIX historicka data | CSV | Zdarma |

### Real-time data

| Zdroj | Data | Cena |
|-------|------|------|
| **IBKR Ideal Pro** | Real-time forex quotes | ~$10/mesic |
| **IBKR US Stocks** | Real-time US akcie (NYSE/NASDAQ) | ~$4.50/mesic |
| **IBKR News** | Reuters/Dow Jones news | Zahrnut v IBKR |
| **IBKR Fundamentals** | Real-time financni data firem | Zahrnut v IBKR |

---

## 7. FAZOVY PLAN

### Faze 1: Zaklad (.NET projekt + data pipeline)
- [ ] Vytvorit .NET solution s projekty dle architektury (vcetne Strategy projektu)
- [ ] Implementovat IBKR TWS API klienta (pripojeni, market data)
- [ ] Nastavit IB Gateway v Dockeru (paper trading)
- [ ] Nastavit PostgreSQL + TimescaleDB (Docker)
- [ ] Sbirat a ukladat OHLCV data pro major forex pary
- [ ] Sbirat a ukladat OHLCV data pro sledovane akcie/ETF
- [ ] Yahoo Finance integrace (historicka data, zakladni fundamenty)
- [ ] Zakladni REST API pro pristup k datum

### Faze 2: Spolecne analyticke moduly
- [ ] Technicke indikatory v C# (SMA, EMA, RSI, MACD, BB, ATR, ADX)
- [ ] Multi-timeframe analyza (D1, H4, H1)
- [ ] Support/Resistance detekce
- [ ] Korelacni matice (forex, akcie, cross-asset)
- [ ] Akciove fundamenty (P/E, PEG, earnings tracking)
- [ ] SEC EDGAR integrace (insider trades, filings)
- [ ] FRED API pro makro data

### Faze 3: Strategy Engine + prvni screeny
- [ ] Implementovat IScreenStrategy rozhrani
- [ ] Strategy Engine - nacitani konfigurace, spousteni screenu
- [ ] **Fallen Angel screen** (prvni konkretni strategie)
- [ ] **Forex Trend screen** (druha strategie)
- [ ] Konfigurace strategii (JSON/DB - watchlist, parametry, alerty)
- [ ] Prvni verze dashboard (SignalR) - vysledky screenu

### Faze 4: ML integrace
- [ ] Stahnout historicka data (Dukascopy forex + Yahoo akcie)
- [ ] Python: Feature engineering (spolecne + forex/akcie specificke)
- [ ] LightGBM training - zvlast forex model, zvlast akciovy model
- [ ] Export modelu do ONNX
- [ ] C#: ONNX Runtime inference
- [ ] Walk-forward backtesting framework
- [ ] Zapojit ML skore do strategy engine

### Faze 5: Sentiment analyza
- [ ] FinBERT sentiment na financni zpravy (ONNX)
- [ ] Claude API pro hlubsi analyzu (earnings calls, SEC filings)
- [ ] COT data analyza (forex)
- [ ] Ekonomicky kalendar integrace
- [ ] Zapojit sentiment do strategy engine

### Faze 6: Dashboard + notifikace + dalsi strategie
- [ ] Plnohodnotny webovy dashboard (per klient, real-time)
- [ ] Research report generovani (jako v sekci 3.7)
- [ ] **Sector Rotation screen** (treti strategie)
- [ ] Telegram/email notifikace pri signalu ze screenu
- [ ] Alerting na klicove udalosti (earnings, makro data, VIX spike)

### Faze 7: Multi-tenant
- [ ] Autentizace a autorizace klientu
- [ ] Kazdy klient: vlastni screeny, watchlisty, alerty
- [ ] Admin rozhrani pro spravu klientu a strategii
- [ ] UI pro konfiguraci screenu (ne jen JSON)

### Faze 8 (budoucnost): Automaticke obchodovani
- [ ] Paper trading pres IBKR API (forex + akcie)
- [ ] Risk management modul (position sizing, max drawdown)
- [ ] Order management (limit, stop, trailing stop)
- [ ] Live trading s malym kapitalem

---

## 8. REALISTICKA OCEKAVANI

### Co muze nastroj delat dobre
- Identifikovat silne trendy a momentum na forexu i akciich
- Kombinovat vice analyz do jednoho prehledu (setri cas)
- Odfiltrovat sum - signal jen kdyz se vic analyzeru shodne
- Upozornit na dulezite fundamentalni udalosti (earnings, makro data)
- Sledovat korelace a divergence (forex pary, akcie vs sektor, cross-asset)
- Detekovat sektorovou rotaci a zmeny trzniho rezimu
- Scoring akcii pred a po earnings

### Co nastroj NEMUZE delat
- Predikovat trh s vysokou presnosti (nikdo to neumi)
- Garantovat zisk (kazda strategie ma ztraty)
- Nahradit pochopeni trhu (nastroj pomaha, nerozhoduje)
- Predvidat black swan udalosti (COVID, valky, bankroty)

### Realisticke metriky
- ML model accuracy na smer: 53-58% (vic je podezrele)
- Sharpe ratio dobre strategie: 0.8-1.5
- Realisticky rocni vynos: 15-25% (pri spravnem RM)
- Nejvetsi nepritel: overfitting a ignorovani poplatku
- Akcie: earnings plays maji vyssi hit rate ale taky vyssi risk (gapy)

---

> **Poznamka**: Tento dokument definuje scope a smer projektu. Detaily implementace se budou upresnovat v jednotlivych fazich.
