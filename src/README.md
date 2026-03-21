# OptimalyTrading - UI/UX Demo (Funkcni Blueprint)

> Datum: 2026-02-15  
> Status: UI/UX Demo Phase (Fake Services)

---

## Vize projektu

**OptimalyTrading** je .NET analyzni platforma pro financni trhy. Kazdy klient (trader) si definuje vlastni strategii/screen a platforma mu automaticky hleda prilezitosti.

### Co to je
- **Modularni analyzni platforma** - ne jeden nastroj, ale system, kam se daji zapojovat ruzne screeny a strategie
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
2. **IB Gateway v Dockeru** - bezi na serveru, nase appka se pripoji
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
- Earnings call transcripts
- News headlines (AP, Reuters)

### 3.6 ML modely

**Pattern detection:**
- Price pattern recognition (head and shoulders, triangles)
- Volume profile analysis
- Order book imbalance prediction

**Predictive models:**
- Short-term price movement prediction (next 1h/4h/24h)
- Volatility regime detection
- Regime classification (trending/ranging/volatile)

---

## 4. UI/UX DEMO - FUNKCNI STRANKY

### 4.1 Dashboard (Hlavni stranka)

**Ucel:** Prehledovy snapshot vsech aktivit a signalu.

**Komponenty:**
- [A] Statistiky (Celkem signalu, Hit Rate, ROI, Sharpe)
- [B] Live price board (top 10 instrumentu)
- [C] Aktualni signaly (poslednich 5 signalu)
- [D] Market regime banner
- [E] Economic calendar widget

**Screenshot:** `docs/screenshots/dashboard.png`

### 4.2 Market Overview (Prehled trhu)

**Ucel:** Komplexni prehled vsech sledovanych instrumentu.

**Komponenty:**
- [A] Filter panel (Screen, Market Type, Sector)
- [B] Instrument table s rozbalovanim
- [C] Technical indicators summary (RSI, MACD, BB)
- [D] Performance chart (1M, 3M, YTD)

**Screenshot:** `docs/screenshots/market-overview.png`

### 4.3 Instrument Detail (Detail jednoho instrumentu)

**Ucel:** Hloubena analyza vybraneho instrumentu.

**Komponenty:**
- [A] Price chart (Candlestick + volume)
- [B] Technical indicators overlay (SMA, BB, RSI, MACD)
- [C] Multi-timeframe analysis (D1/H4/H1)
- [D] Fundamental data card
- [E] Sentiment score card
- [F] Historical signals for this instrument

**Screenshot:** `docs/screenshots/instrument-detail.png`

### 4.4 My Screens (Moje screeny)

**Ucel:** Sprava a spusteni vlastnich screenu.

**Komponenty:**
- [A] Screen list (Fallen Angel, Forex Trend, Sector Rotation)
- [B] Screen configuration preview
- [C] Run button (spusti screen a ukaze vysledky)
- [D] Results table s moznosti exportu

**Screenshot:** `docs/screenshots/my-screens.png`

### 4.5 Screen Config (Konfigurace screenu)

**Ucel:** Definice a uprava vlastnich screenu.

**Komponenty:**
- [A] Screen name a description
- [B] Watchlist selection
- [C] Filter parameters (financial ratios, technical conditions)
- [D] Signal rules (entry/exit conditions)
- [E] Alert configuration

**Screenshot:** `docs/screenshots/screen-config.png`

### 4.6 History signálu

**Ucel:** Kompletni historie vsech signalu. Trader odpovida na: "Jak se mi dari celkove? Ktere screeny funguji? Kde se zlepsit?"

**UX princip:** Analyticka stranka - storytelling. Stranka neni jen tabulka s cisly. Vypravi pribeh: "celkovy vykon" → "vizualni trend" → "filtruj detail" → "konkretni zaznamy".

**Komponenty:**

#### [A] Souhrnne statistiky (4 stat karty)

```
+----------------+  +----------------+  +----------------+  +----------------+
| Celkem signalu |  | Hit Rate       |  | Prumerny ROI   |  | Sharpe Ratio   |
| 127            |  | 58%            |  | +42%           |  | 1.2            |
| +12 tento mes. |  | ▲ +3% vs min. |  | ▲ +5% vs min. |  | ▲ stabilni     |
+----------------+  +----------------+  +----------------+  +----------------+
```

- Velke cislo (h1)
- Pod nim maly trend text (zeleny/cerveny dle smeru)
- Ikony: `ti-signal`, `ti-target`, `ti-trending-up`, `ti-chart-bar`

#### [B] Performance chart (plna sirka)

**Pozice:** Pod stat kartami. Vizualni pribeh uspesnosti.
**Ucel:** "Jdu nahoru nebo dolu?" - kumulativni return krivka za posledni rok.

ApexCharts area chart (Sparkline.js):
```
Kumulativni return (%)
 +80% |                                          ╱╱
 +60% |                                    ╱╱╱╱╱╱
 +40% |                              ╱╱╱╱╱╱
 +20% |              ╱╱╲╲╱╱╱╱╱╱╱╱╱╱
   0% |╱╱╱╱╱╱╱╱╱╱╱╱╱
 -20% |
      +----+----+----+----+----+----+----+----+----+----+----+----
      Mar  Apr  May  Jun  Jul  Aug  Sep  Oct  Nov  Dec  Jan  Feb
```

- Area chart: zeleny fill kdyz nad 0%, cerveny kdyz pod
- Cary pro kazdy screen zvlast (Fallen Angel modra, Forex Trend zelena) + celkovy soucet tucne
- Tooltip: datum + return + pocet signalu
- Vyska: 200px (kompaktni, neni to hlavni obsah)
- Legenda: nazvy screenu s barvami

#### [C] Filtry

Horizontalni rada filtru nad tabulkou:

```
Screen: [Vsechny  ▼]  |  Datum: [Od: __/__/__] [Do: __/__/__]  |  Smer: [Vsechny ▼]  |  Status: [Vsechny ▼]  |  [Filtrovat]  [Reset]
```

- Screen ComboBox: Vsechny / Fallen Angel / Forex Trend / Sector Rotation
- Date range: dva datepickery (DotVVM easepick)
- Smer: Vsechny / Long / Short
- Status: Vsechny / Uspech / Neuspech / Otevreno
- Filtrovat button (primary) + Reset button (outline)

#### [D] Tabulka signalu

Plna tabulka s razenim a strankovanim (dle MasterProject Users page vzoru):

```
| Datum    | Screen        | Ticker  | Smer  | Conf. | Vstup   | Aktualne | Return | Status    |
|----------|---------------|---------|-------|-------|---------|----------|--------|-----------|
| 15.2.26  | Fallen Angel  | NFLX   | LONG  | 82%   | $425    | $425     | 0%     | ~ NOVY    |
| 14.2.26  | Forex Trend   | EUR/USD| LONG  | 72%   | 1.0850  | 1.0862   | +0.11% | ~ OTEVRENO|
| 10.2.26  | Fallen Angel  | DIS    | LONG  | 75%   | $85     | $92      | +8.2%  | ~ OTEVRENO|
| ...50 zaznamu celkem...                                                                       |
```

- Razeni: kliknuti na hlavicku sloupce (vzestupne/sestupne)
- Strankovani: 10/20/50 na stranku (ComboBox dole)
- Ticker jako link -> InstrumentDetail
- Barveni jako vsude jinde (status badge, return barva)

Strankovani dole:
```
Zobrazeno 1-10 z 50  |  [10 ▼] na stranku  |  [<] [1] [2] [3] [4] [5] [>]
```

**Screenshot:** `docs/screenshots/history.png`

---

## 5. ARCHITEKTURA

### Solution struktura

```
OptimalyTrading.sln
├── Main/                                    ASP.NET Core entry point
├── src/
│   ├── OptimalyTrading.Domain/              Entity, Interfaces, Enums
│   │   ├── Models/
│   │   │   ├── Instrument.cs                Ticker, Name, MarketType, Exchange
│   │   │   ├── Candle.cs                    OHLCV + Timestamp + Timeframe
│   │   │   ├── TechnicalIndicators.cs       RSI, MACD, SMA, EMA, BB, ATR, ADX
│   │   │   ├── Signal.cs                    Direction, Confidence, SL, TP, Modules
│   │   │   ├── ScreenConfig.cs              ScreenType, Parameters JSON, Watchlist
│   │   │   ├── ScreenResult.cs              Hity co prosly filtrem
│   │   │   ├── Alert.cs                     Channel, Status, TriggeredAt
│   │   │   ├── MarketRegime.cs              RiskOn/Off/Neutral, VIX, SPY, DXY
│   │   │   ├── SectorPerformance.cs         ETF, Change%, Momentum
│   │   │   ├── EconomicEvent.cs             Name, DateTime, Impact, Currency
│   │   │   ├── FundamentalData.cs           PE, PEG, DE, Revenue, FCF, EPS
│   │   │   └── SentimentScore.cs            Score, Sources, Summary
│   │   ├── Interfaces/
│   │   │   ├── IMarketDataService.cs        GetInstruments, GetCandles, GetLivePrice
│   │   │   ├── ITechnicalAnalysisService.cs GetIndicators, GetMTFAnalysis
│   │   │   ├── IFundamentalService.cs       GetFundamentals, GetEarnings, GetInsider
│   │   │   ├── IScreenService.cs            GetConfigs, SaveConfig, RunScreen
│   │   │   ├── ISignalService.cs            GetSignals, GetHistory, GetStats
│   │   │   ├── IAlertService.cs             GetAlerts, CreateAlert, MarkRead
│   │   │   ├── IMarketRegimeService.cs      GetCurrentRegime, GetSectors
│   │   │   ├── IEconomicCalendarService.cs  GetUpcomingEvents
│   │   │   ├── ISentimentService.cs         GetSentiment, GetSummary
│   │   │   └── ICorrelationService.cs       GetMatrix, GetPairCorrelation
│   │   └── Enums/
│   │       ├── MarketType.cs                Forex, Stock, ETF, Index
│   │       ├── SignalDirection.cs            Long, Short, Neutral
│   │       ├── Timeframe.cs                 M1, M5, M15, H1, H4, D1, W1
│   │       ├── ScreenType.cs                FallenAngel, ForexTrend, SectorRotation
│   │       ├── AlertChannel.cs              Telegram, Email, Dashboard
│   │       └── MarketRegimeType.cs          RiskOn, RiskOff, Neutral
│   │
│   ├── OptimalyTrading.DataLayer/           EF Core, Repositories
│   │   ├── Data/TradingDbContext.cs
│   │   ├── Repositories/GenericRepository.cs
│   │   └── Migrations/
│   │
│   ├── OptimalyTrading.DTO/                 Data Transfer Objects
│   │   ├── InstrumentDto.cs
│   │   ├── CandleDto.cs
│   │   ├── SignalDto.cs
│   │   ├── ScreenConfigDto.cs
│   │   ├── ScreenResultDto.cs
│   │   └── ...
│   │
│   ├── OptimalyTrading.ServiceLayer/        Business logika
│   │   ├── Interfaces/                      (reexport z Domain)
│   │   ├── Mock/                            FAKE implementace pro demo
│   │   │   ├── MockMarketDataService.cs     Staticka OHLCV data, fake live prices
│   │   │   ├── MockTechnicalAnalysisService.cs  Predpocitane indikatory
│   │   │   ├── MockFundamentalService.cs    Realisticke fundamenty (AAPL, NVDA...)
│   │   │   ├── MockScreenService.cs         Fake screen results
│   │   │   ├── MockSignalService.cs         Predgenerovane signaly
│   │   │   ├── MockAlertService.cs          Fake alerty
│   │   │   ├── MockMarketRegimeService.cs   Staticke trzni rezimy
│   │   │   ├── MockEconomicCalendarService.cs  Fake udalosti
│   │   │   ├── MockSentimentService.cs      Fake sentiment skore
│   │   │   └── MockCorrelationService.cs    Staticka korelacni matice
│   │   └── Services/                        (prazdne - pro budouci realne impl.)
│   │
│   ├── OptimalyTrading.UtilitiesLayer/      AutoMapper profiles
│   │   └── MappingProfiles/AppMappingProfile.cs
│   │
│   └── OptimalyTrading.Web/                 Views, ViewModels, Controls
│       ├── Views/
│       │   ├── MasterPages/
│       │   │   ├── TradingMasterPage.dotmaster
│       │   │   └── AuthLayout.dotmaster
│       │   ├── Controls/
│       │   │   ├── Layout/
│       │   │   │   ├── SidebarNavigation.dotcontrol
│       │   │   │   ├── Logo.dotcontrol
│       │   │   │   └── UserMenu.dotcontrol
│       │   │   ├── Trading/
│       │   │   │   ├── PriceCard.dotcontrol
│       │   │   │   ├── SignalBadge.dotcontrol
│       │   │   │   ├── RegimeBanner.dotcontrol
│       │   │   │   └── SectorMap.dotcontrol
│       │   │   └── ToastContainer.dotcontrol
│       │   ├── Dashboard.dothtml
│       │   ├── MarketOverview.dothtml
│       │   ├── InstrumentDetail.dothtml
│       │   ├── MyScreens.dothtml
│       │   ├── ScreenConfig.dothtml
│       │   └── History.dothtml
│       ├── ViewModels/
│       │   ├── TradingMasterPageViewModel.cs
│       │   ├── DashboardViewModel.cs
│       │   ├── MarketOverviewViewModel.cs
│       │   ├── InstrumentDetailViewModel.cs
│       │   ├── MyScreensViewModel.cs
│       │   ├── ScreenConfigViewModel.cs
│       │   └── HistoryViewModel.cs
│       └── wwwroot/
│           ├── css/
│           │   ├── ot-variables.css         CSS custom properties (OT barvy, spacing)
│           │   ├── ot-components.css         Sdilene komponenty (badges, banners, bary)
│           │   ├── ot-charts.css            Styly pro grafy a heatmapy
│           │   └── ot-pages.css             Page-specificke overrides
│           ├── js/
│           │   ├── core/                    Sdilene utility (zadne UI, zadne DOM)
│           │   │   ├── formatters.js        Cisla, ceny, procenta, datumy
│           │   │   ├── color-utils.js       Dynamicke barvy (heatmapa, price change)
│           │   │   └── constants.js         Thresholds, limity, enum mapovani
│           │   ├── charts/                  Vykreslovani grafu (1 soubor = 1 typ)
│           │   │   ├── chart-bridge.js      Entry point (ScriptModuleResource)
│           │   │   ├── CandlestickChart.js  Lightweight Charts wrapper
│           │   │   ├── IndicatorOverlay.js   SMA, BB, Volume overlays
│           │   │   ├── Sparkline.js         ApexCharts mini sparkline
│           │   │   └── Heatmap.js           Korelacni heatmapa renderer
│           │   ├── components/              UI komponenty (1 soubor = 1 komponenta)
│           │   │   ├── ThemeSwitcher.js     Light/dark mode
│           │   │   └── Toast.js             Toast notifikace
│           │   └── pages/                   Page-specificka inicializace (bridge → DotVVM)
│           │       ├── dashboard-module.js          Dashboard init
│           │       ├── market-overview-module.js     Market Overview init
│           │       ├── instrument-detail-module.js   Detail instrumentu init
│           │       ├── my-screens-module.js          Moje Screeny init
│           │       └── history-module.js             Historie init
│           ├── lib/                         Vendor knihovny (libman.json)
│           │   ├── lightweight-charts/
│           │   │   └── lightweight-charts.standalone.production.js
│           │   └── apexcharts/
│           │       └── apexcharts.min.js
│           ├── dist/                        Tabler CSS/JS/Icons (z MasterProject)
│           └── img/
│               ├── logo.svg
│               └── favicon.ico
│
├── tests/
│   └── OptimalyTrading.Tests/
│
└── docker-compose.yml                       PostgreSQL
```

### SOLID Fake Service Pattern

```
Interface (Domain)           Mock (ServiceLayer/Mock)         Real (budouci)
IMarketDataService    --->   MockMarketDataService      --->  IbkrMarketDataService
ITechnicalAnalysisService -> MockTechnicalAnalysisService ->  TechnicalAnalysisService
IFundamentalService   --->   MockFundamentalService      --->  YahooFundamentalService
...
```

DI registrace (snadno prepinatelne):
```csharp
// Demo faze - mock services
services.AddScoped<IMarketDataService, MockMarketDataService>();
// Produkce - real services
// services.AddScoped<IMarketDataService, IbkrMarketDataService>();
```

---

## 6. BRAND & DESIGN SYSTEM

### Barvy (z OptimalyHome)

| Token | Hex | Pouziti |
|-------|-----|---------|
| `--ot-primary` | `#206bc4` | Hlavni akce, aktivni prvky, linky, focus states |
| `--ot-secondary` | `#626976` | Sekundarni text, neaktivni prvky |
| `--ot-success` | `#2fb344` | Pozitivni stavy, LONG signaly, rust ceny |
| `--ot-danger` | `#dc2626` | Negativni stavy, SHORT signaly, pokles ceny |
| `--ot-warning` | `#f59e0b` | Varovani, nadchazejici udalosti |
| `--ot-info` | `#4299e1` | Informacni hlasky, neutral signaly |
| `--ot-bg-dark` | `#1e293b` | Sidebar pozadi, tmave sekce |
| `--ot-text-primary` | `#1f2937` | Hlavni text |
| `--ot-text-muted` | `#6b7280` | Tlumeny text, popisky |
| `--ot-border` | `#e5e7eb` | Ohraniceni karet, oddelovace |
| `--ot-gradient` | `linear-gradient(135deg, #667eea, #764ba2)` | Akcent, specialni prvky |

### Ikonografie

- **Tabler Icons** (`ti ti-*`) - konzistentne s MasterProject a OptimalyHome
- Klicove ikony: `ti-chart-line` (grafy), `ti-trending-up/down` (smer), `ti-shield-check` (signaly), `ti-bell` (alerty), `ti-settings` (konfigurace), `ti-layout-dashboard` (dashboard)

### Typografie

- System font stack z Tabler (bez vlastnich fontu)
- Heading sizes: h1=1.5rem, h2=1.25rem, h3=1.125rem
- Body: responsive 14-16px

### Logo

- Text logo: "OptimalyTrading" v sidebar + navbar
- SVG logo z MasterProject vzoru (upraveny text)
- Favicon: `favicon.ico` s OT inicialy

---

## 7. TECHNICKÉ DETAILY

### DI Registrace (Program.cs)

```csharp
builder.Services.AddDotVVM<DotvvmStartup>();
builder.Services.AddDataLayer(builder.Configuration);
builder.Services.AddAutoMapper(typeof(AppMappingProfile).Assembly);
builder.Services.AddMockServices();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddTransient<TradingMasterPageViewModel>();
builder.Services.AddTransient<DashboardViewModel>();
builder.Services.AddTransient<LoginViewModel>();
builder.Services.AddTransient<MarketOverviewViewModel>();
builder.Services.AddTransient<InstrumentDetailViewModel>();
builder.Services.AddTransient<MyScreensViewModel>();
builder.Services.AddTransient<ScreenConfigViewModel>();
```

### Mock Services (Fake Data)

| Service | Datový obsah |
|---------|-------------|
| MockMarketDataService | 20+ instrumentů (forex + akcie), OHLCV data |
| MockTechnicalAnalysisService | Predpočítané indikátory (RSI, MACD, SMA, BB, ATR, ADX) |
| MockFundamentalService | Realistické fundamenty (AAPL, NVDA, MSFT...) |
| MockScreenService | 5 screenů (FallenAngel, ForexTrend, SectorRotation...) |
| MockSignalService | 50 historických signalů + fake statistiky |
| MockAlertService | Fake alerty (Telegram, Email, Dashboard) |
| MockMarketRegimeService | Statické tržní režimy (RiskOn/Off/Neutral) |
| MockEconomicCalendarService | Fake ekonomické události |
| MockSentimentService | Fake sentiment skóre pro instrumenty |

### Chartové knihovny

- **Lightweight Charts** - Candlestick grafy (H1, D1, W1)
- **ApexCharts** - Area chart pro performance, Sparkline pro mini grafy

---

## 8. NEXT STEPS

1. **UI/UX Demo Phase** - Dokončit všechny stránky s fake daty
2. **Real Data Integration** - Nahradit mocky za realné API (IBKR, Yahoo Finance)
3. **ML Module** - Přidat machine learning modely
4. **Multi-tenant** - Podpora pro více klientů
5. **Backtesting Engine** - Historická testování strategií

---

*Generated: 2026-02-15*
