# UI Design — Pipeline Live Dashboard

> **Filozofie:** Vizuální kanban / waterfall kde tokeny "propadávají" stage po stage v reálném čase. Uživatel vidí KAŽDÝ krok a může se UČIT pozorováním.

---

## Cíle UI

1. **Real-time vizualizace** — token se objeví, projde stage, rozhodne se BUY/SKIP
2. **Učící nástroj** — vidíš PROČ token uspěl/selhal v každé vrstvě
3. **Manuální override** — můžeš pozorovat (paper trading) nebo zasáhnout
4. **Performance feedback** — víš jak dobře tvůj algoritmus reálně funguje
5. **Žádný information overload** — max 50 tokenů v pipeline, max 30 positions

---

## Architektura UI: 4 hlavní views

| View | Co ukazuje | Kdy ho používáš |
|------|-----------|-----------------|
| **1. Pipeline Live** | Hlavní waterfall, tokeny propadávají stages | 90% času |
| **2. Token Detail** | Klik na token → score breakdown, charts, activity | Hlubší analýza |
| **3. Position Detail** | Klik na active position → exit ladder, smart money exit watch | Risk management |
| **4. Performance** | Funnel, statistics, trade history | Učení, vyhodnocení |

---

## VIEW 1: Pipeline Live (hlavní dashboard)

```
┌──────────────────────────────────────────────────────────────────────────────┐
│  OptimalyTrading — Pipeline Live                  ⚙️  Settings  [Pause]      │
│  Total today: 14,238 tokens | Bought: 12 | Active: 8 | P&L: +$84.50          │
└──────────────────────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────────────────────┐
│ 🔥 STAGE 0: FIREHOSE (PumpPortal WebSocket)         Last 60s: 18 new tokens  │
│ ─────────────────────────────────────────────────────────────────────────── │
│ ▼ ▼ ▼ ▼ ▼  (vertical scroll — newest at top)                                 │
│                                                                              │
│ 14:23:42  PEPE2     creator: 9pNm...x2Bv    →  ⏬ analyzing                  │
│ 14:23:39  MOONX     creator: 7xKj...m8Pq    →  ⏬ analyzing                  │
│ 14:23:36  CATX      creator: 4tRe...y2Zm    →  ⏬ analyzing                  │
│ 14:23:34  DOGEX     creator: 2yHb...c8Ld    →  ⏬ analyzing                  │
│ 14:23:31  ROCKET    creator: 5dEf...g3Hk    →  ⏬ analyzing                  │
└──────────────────────────────────────────────────────────────────────────────┘
                              │
                              │ Tokens flow down
                              ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│ 🛡️ STAGE 1: QUICK FILTER (mint/freeze/honeypot)   80% drop rate              │
│ ─────────────────────────────────────────────────────────────────────────── │
│   IN PROGRESS                              REJECTED         PASSED            │
│   ┌──────────────────────┐   ┌─────────────────────┐  ┌──────────────────┐  │
│   │ 🟡 PEPE2  checking..  │   │ ❌ MOONX honeypot   │  │ ✅ CATX → next   │  │
│   │ 🟡 ROCKET checking..  │   │ ❌ DOGEX mint!=null │  │ ✅ FROGY → next  │  │
│   │ ⏱️ avg 320ms           │   │ ❌ XYZAB freeze!=null│  │                  │  │
│   └──────────────────────┘   └─────────────────────┘  └──────────────────┘  │
│   Today: 14,180 checked    Today: 11,344 rejected     Today: 2,836 passed   │
└──────────────────────────────────────────────────────────────────────────────┘
                              │
                              │ Survivors (~4/min)
                              ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│ 🔬 STAGE 2-6: ANALYSIS PIPELINE (re-eval každých 30s, max 5 min)             │
│ ─────────────────────────────────────────────────────────────────────────── │
│                                                                              │
│ Token   Age    V1 V2  V3  V4  V5  V6  Mult  SCORE   Trend  Status           │
│ ════════════════════════════════════════════════════════════════════════════ │
│ CATX    4:32   ✅ 22  20  18  20   8  1.5    132    ↗     ⚡ EXECUTING       │
│ FROGY   3:15   ✅ 18  22  15  10   5  1.5     90    ↗     ✅ BUY decision    │
│ ROCKET  2:48   ✅ 20  18  20  20   8  1.0     86    ↗     ✅ BUY decision    │
│ PEPE2   1:55   ✅ 15  15  15  10   5  1.5     90    ↗     🟢 buy soon?       │
│ DOGEX   1:30   ✅ 15  10   8  10   5  1.0     48    →     🟡 watching        │
│ ABCD    2:20   ✅  5   8   2   0   0  0.7      11   ↘     🔴 will skip       │
│ MOONS   0:45   ✅  -   -   -   -   -  -        --   --    ⏳ too early        │
│ XYZX    0:30   ✅  -   -   -   -   -  -        --   --    ⏳ too early        │
│                                                                              │
│ Currently in pipeline: 47 / 50 max | Capacity: ████████░░ 94%                │
└──────────────────────────────────────────────────────────────────────────────┘
                              │
              ┌───────────────┴───────────────┐
              │                               │
              ▼ (BUY)                         ▼ (SKIP/REJECT)
┌──────────────────────────────┐   ┌──────────────────────────────────────────┐
│ 💰 STAGE 7: EXECUTION         │   │ 🗑️ DROPPED                                │
│ ──────────────                │   │ ──────────────                           │
│ ⚡ Buying CATX...             │   │ ABCD     score 11   reason: low quality   │
│   amount: 0.05 SOL            │   │ XXX1     score 32   reason: bundle       │
│   via: Photon                 │   │ XXX2     score 28   reason: dev dump     │
│   tx: 5xH2k...                │   │ ... 2,800+ today                         │
│   ETA: <2s                    │   │                                          │
│                               │   │                                          │
│ ✅ FROGY bought @ 0.0001       │   │                                          │
│ ✅ ROCKET bought @ 0.00008     │   │                                          │
└──────────────────────────────┘   └──────────────────────────────────────────┘
              │
              ▼ (entering monitoring)
┌──────────────────────────────────────────────────────────────────────────────┐
│ 📊 ACTIVE POSITIONS (separate pipeline)              8 active | +$84.50 P&L  │
│ ─────────────────────────────────────────────────────────────────────────── │
│ Token   Entry      Current    Multi   P&L      Action              Held     │
│ ════════════════════════════════════════════════════════════════════════════ │
│ MOONX   $0.00010   $0.00050   5.0x   +$22.50   ✅ TP1 hit (50%)    1h 15m   │
│ ROCKET  $0.00008   $0.00024   3.0x   +$15.00   📊 monitoring        45m     │
│ FROGY   $0.00012   $0.00010   0.83x  -$1.50    🔴 -17% (SL: -50%)   12m     │
│ ...                                                                          │
└──────────────────────────────────────────────────────────────────────────────┘
```

### Klíčové vizuální principy

#### Princip 1: Tokeny "padají" shora dolů
- Nový token se objeví NAHOŘE (Firehose)
- Po 320ms "spadne" do Stage 1
- Pokud projde, "spadne" dál do Analýzy
- V Analýze "leží" 5 minut a postupně mu roste skóre
- Pak buď spadne do Execution (BUY) nebo do Dropped (SKIP)
- Po nákupu se "přesouvá" do Active Positions

**Animace:** smooth slide between stages + barevná indikace (zelená pass, červená fail, žlutá analyzing).

#### Princip 2: Skóre se vyvíjí v čase
Token zůstává v Analysis až 5 minut. Každých 30s se přepočítá skóre:

```
Token: PEPE2
T+30s:  V1 ✅ V2 5  V3 -  V4 -  V5 -  V6 -  Score: 5
T+60s:  V1 ✅ V2 10 V3 8  V4 -  V5 -  V6 -  Score: 18
T+90s:  V1 ✅ V2 15 V3 12 V4 5  V5 -  V6 -  Score: 32
T+120s: V1 ✅ V2 15 V3 15 V4 10 V5 -  V6 -  Score: 40
T+150s: V1 ✅ V2 15 V3 15 V4 12 V5 10 V6 -  Score: 52
T+180s: V1 ✅ V2 15 V3 15 V4 15 V5 20 V6 5  Score: 70  ← BUY!
```

**Šipka u každého řádku ukazuje TREND:**
- ↗ rostoucí skóre (zlepšuje se)
- → stabilní
- ↘ klesající (zhoršuje se — pravděpodobně dump nebo manipulace)

#### Princip 3: Dvě oddělené pipeline na jednom screenu
- **HORNÍ ČÁST:** Detection pipeline (Stages 0-7)
- **DOLNÍ ČÁST:** Active positions (samostatné, paralelně)

Spojuje je jen "BUY decision". Po nákupu token žije svým životem v Active Positions a NEZATĚŽUJE detection capacity.

---

## VIEW 2: Token Detail (klik na řádek v pipeline)

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ 🔍 PEPE2  (token detail)                                          [✖ Close] │
│ Address: 7xK3...m8Pq | Created: 14:23:42 | Age: 1m 55s | Score: 90 ↗ BUY    │
│ ─────────────────────────────────────────────────────────────────────────── │
│                                                                              │
│ ┌─ SCORE EVOLUTION ──────────┐  ┌─ PRICE CHART ────────────────────────────┐│
│ │  100 ┤        ╭─●─●        │  │ $0.0002 ┤                  ╭───          ││
│ │   80 ┤      ╭─●            │  │         ┤              ╭───              ││
│ │   60 ┤    ╭─●              │  │ $0.0001 ┤        ╭─────                   ││
│ │   40 ┤  ╭─●                │  │         ┤    ╭───                         ││
│ │   20 ┤╭─●                  │  │ $0.00005┤────                             ││
│ │    0 ┤●                    │  │         └────────────────────────────────  ││
│ │      0  30 60 90 120 150 s │  │         T+0  T+30s T+60s T+90s T+120s    ││
│ └────────────────────────────┘  └──────────────────────────────────────────┘│
│                                                                              │
│ ┌─ LAYER BREAKDOWN ──────────────────────────────────────────────────────┐  │
│ │ V1 Bezpečnost      ✅ Pass  (mint ✅, freeze ✅, LP ✅, no honeypot ✅)  │  │
│ │ V2 Dev Wallet      15/25    Verified successful (3 tokens, 2 grad'd) │  │
│ │ V3 Holders         15/25    47 unique, top10=12% (excellent)          │  │
│ │ V4 Velocity        15/20    Linear growth, 0.5 SOL avg trade          │  │
│ │ V5 Smart Money     20/20    🔥 CLUSTER! 3 smart wallets in 90s        │  │
│ │ V6 Social          5/10     Mentions +200%, sentiment +0.4            │  │
│ │ × Narrative        1.5      Frog memes (current hot narrative)         │  │
│ │ ────────────────────────────────────────────────────────────────────  │  │
│ │ FINAL: (15+15+15+20+5) × 1.5 = 105 → STRONG_BUY                       │  │
│ └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│ ┌─ LIVE ACTIVITY ────────────────────────────────────────────────────────┐  │
│ │ 14:25:32  Whale 7xKj...x2Bv bought 1.5 SOL (smart money #1)           │  │
│ │ 14:25:18  Wallet 9pNm...m8Pq bought 0.8 SOL (smart money #2)          │  │
│ │ 14:24:55  KOL @cryptoking22 mentioned $PEPE2 on Twitter                │  │
│ │ 14:24:30  47th unique holder reached                                   │  │
│ │ 14:23:42  Token created by 9pNm...x2Bv                                 │  │
│ └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│ ┌─ ACTIONS ──────────────────────────────────────────────────────────────┐  │
│ │ [⚡ EXECUTE BUY NOW]    [⏸️ WATCH MANUALLY]    [🚫 BLACKLIST CREATOR]   │  │
│ │ [📈 OPEN ON DEXSCREENER] [🔍 OPEN ON GMGN]    [📊 EXPORT JSON]         │  │
│ └────────────────────────────────────────────────────────────────────────┘  │
└──────────────────────────────────────────────────────────────────────────────┘
```

### Komponenty Token Detail

1. **Score Evolution chart** — jak se skóre vyvíjelo v čase (sparkline)
2. **Price chart** — paralelní cenová křivka (vidíš korelaci skóre vs cena)
3. **Layer Breakdown** — proč má každá vrstva to skóre které má
4. **Live Activity feed** — chronologický log eventů (real-time append)
5. **Actions** — manuální override + odkazy na external tools

---

## VIEW 3: Active Position Detail (klik na position)

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ 💼 MOONX  (active position)                                       [✖ Close] │
│ Bought: 14:08:32 | Held: 1h 15m | Entry: $0.0001 | Current: $0.0005          │
│ ─────────────────────────────────────────────────────────────────────────── │
│                                                                              │
│ ┌─ P&L ──────────────────────────────────────────────────────────────────┐  │
│ │ Invested:    $7.50 (0.05 SOL)                                          │  │
│ │ Current:     $30.00 (after TP1 already taken)                          │  │
│ │ Realized:    +$22.50 (50% sold at 5×)                                  │  │
│ │ Unrealized:  +$15.00 (50% still held)                                  │  │
│ │ Total P&L:   +$37.50  (+500%)                                          │  │
│ └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│ ┌─ EXIT LADDER ──────────────────────────────────────────────────────────┐  │
│ │ ✅ TP1: 5x  → Sell 50%  ✓ DONE @ 14:42  (sold for $25)                  │  │
│ │ ⏳ TP2: 10x → Sell 25%  pending (target: $0.001)                       │  │
│ │ ⏳ TP3: 50x → Sell 25%  pending (target: $0.005)                       │  │
│ │ 🛑 SL:  -50% → Sell all (target: $0.000025) — risk: $-3.75             │  │
│ └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│ ┌─ SMART MONEY EXIT WATCH 🚨 ────────────────────────────────────────────┐  │
│ │ Smart wallet 7xKj...x2Bv has NOT sold yet ✅                            │  │
│ │ Smart wallet 9pNm...m8Pq has sold 30% ⚠️                                │  │
│ │ → Recommendation: tighten TP3 or take more profit at 10×                │  │
│ └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│ [💸 SELL NOW] [⚙️ ADJUST EXITS] [📊 EXPORT TRADE]                            │
└──────────────────────────────────────────────────────────────────────────────┘
```

### Klíčová feature: Smart Money Exit Watch

**Logika:** Když smart money kteří původně koupili začnou prodávat = signál k exit ze strany lidí kteří VĚDÍ.

```python
def smart_money_exit_alert(position):
    original_smart_buyers = position.smart_money_buyers_at_entry
    
    alerts = []
    for buyer in original_smart_buyers:
        sold_pct = buyer.position_sold_percent
        if sold_pct > 0:
            severity = "ℹ️"
            if sold_pct > 30:
                severity = "⚠️"
            if sold_pct > 70:
                severity = "🚨"
            alerts.append({
                "wallet": buyer.address,
                "sold_pct": sold_pct,
                "severity": severity,
            })
    
    # Pokud 2+ smart money sold > 50% → urgent exit
    urgent = sum(1 for a in alerts if a["sold_pct"] > 50)
    if urgent >= 2:
        return "URGENT_EXIT_SUGGESTED"
    
    return alerts
```

---

## VIEW 4: Performance / Statistics (samostatná tab)

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ 📊 PERFORMANCE                                            Range: [Today ▼]   │
│ ─────────────────────────────────────────────────────────────────────────── │
│                                                                              │
│ ┌─ FUNNEL TODAY ─────────────────────────────────────────────────────────┐  │
│ │ Detected:        14,238   ████████████████████████████████   100.0%    │  │
│ │ Passed Stage 1:   2,840   ██████                              19.9%    │  │
│ │ Reached Score:    1,128   ███                                  7.9%    │  │
│ │ Score > 60:         247                                        1.7%    │  │
│ │ Score > 75:          54                                        0.4%    │  │
│ │ Bought:              12                                        0.08%   │  │
│ │ ▲ Profitable:         8                                        67%     │  │
│ │ ▼ Loss:               4                                        33%     │  │
│ └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│ ┌─ WHY TOKENS REJECTED ──────┐  ┌─ TIME-OF-DAY HEATMAP ──────────────────┐  │
│ │ Honeypot:        4,231 35% │  │       0  4  8 12 16 20 (UTC)            │  │
│ │ Mint not revoked 2,891 24% │  │ Mon  ░░░░▓▓██████▓▓▓░ best 14-18h      │  │
│ │ Bundle detected  1,820 15% │  │ Tue  ░░░░▓▓██████▓▓▓░                   │  │
│ │ Single funder    1,430 12% │  │ Wed  ░░░▓▓▓████▓▓▓▓░                    │  │
│ │ Dev dumping        650  5% │  │ ...                                      │  │
│ │ Fresh wallets       290  2%│  └─────────────────────────────────────────┘  │
│ │ Other:              900  7%│                                              │
│ └────────────────────────────┘                                              │
│                                                                              │
│ ┌─ TODAY'S TRADES ───────────────────────────────────────────────────────┐  │
│ │ #  Token    Bought  Score  Outcome    P&L                              │  │
│ │ 1  MOONX    14:08   105    +500% (TP1) +$22.50                        │  │
│ │ 2  ROCKET   14:21    86    +200% (TP1) +$15.00                        │  │
│ │ 3  FROGY    14:35    90    -17% (open)  -$1.50                        │  │
│ │ ... 9 more ...                                                         │  │
│ └────────────────────────────────────────────────────────────────────────┘  │
└──────────────────────────────────────────────────────────────────────────────┘
```

### Učící hodnota Performance tabu

Pozorováním funnelu se naučíš:
- Jaký je realistický conversion rate (typicky < 0.1% z firehose → bought)
- Které score thresholdy fungují (možná 75 je moc nízké, 85 je lepší)
- Kdy je nejlepší trading hour (heatmap odhalí pattern)
- Jaké jsou nejčastější rejection reasons (kde optimalizovat detekci)

---

## Tech Stack

### Backend (Python)

```
- FastAPI (REST endpoints + WebSocket server)
- asyncio pro paralelní zpracování
- WebSocket → frontend (real-time push)
- In-memory state (Redis pro production)
- Pydantic models pro type safety
```

### Frontend — 3 možnosti

| Option | Pros | Cons | Hodnocení |
|--------|------|------|-----------|
| **DotVVM** | Známé, rychlý vývoj | Real-time animace omezené | ⭐⭐ |
| **React + TanStack** | Massive ecosystem, Framer Motion | Více setup | ⭐⭐⭐⭐⭐ |
| **SvelteKit** | Nejlehčí, nejrychlejší | Menší ecosystem | ⭐⭐⭐⭐ |

**Doporučení: React** — důvody:
- Massive ecosystem (charty: Recharts, lightweight-charts)
- **Framer Motion** pro "padání" animace
- TailwindCSS pro rychlé prototypování
- Mnoho příkladů crypto dashboardů

### Komponenty knihovny

```
- shadcn/ui                — krásné komponenty (tabulky, dialogy)
- Recharts                 — score evolution, funnel charts
- lightweight-charts       — price charts (TradingView style)
- Framer Motion            — animace propadávání
- TanStack Query           — server state management
- Zustand                  — client state (active positions, filtry)
```

### Animace propadávání

```typescript
// Framer Motion příklad
<motion.div
  layout                          // automatický transition při změně pozice
  initial={{ opacity: 0, y: -20 }} // start: shora, neviditelný
  animate={{ opacity: 1, y: 0 }}   // animuj na pozici
  exit={{ opacity: 0, x: 100 }}   // konec: vyjet doprava (do Dropped)
  transition={{ duration: 0.4 }}
>
  <TokenCard token={token} />
</motion.div>
```

**Effect:** Token se objeví v Stage 0, smoothly slide down do Stage 1, pak buď slide right do Dropped nebo down do Stage 2. Krásné a INFORMATIVNÍ.

---

## Real-time data flow

```
┌──────────────────────┐
│ PumpPortal WebSocket │   "new token created"
└──────────┬───────────┘
           │
           ▼
┌──────────────────────┐
│ Python Backend       │
│ - State machine      │
│ - Pipeline stages    │
│ - Score calculation  │
└──────────┬───────────┘
           │ WebSocket emit:
           │ { type: "token_update", 
           │   token: {...}, 
           │   stage: "analysis",
           │   score: 75 }
           ▼
┌──────────────────────┐
│ React Frontend       │
│ - Zustand store      │
│ - Auto-update UI     │
│ - Animations         │
└──────────────────────┘
```

**Jediný zdroj pravdy:** Backend. UI jen REFLEKTUJE state, nemění logiku.

---

## Filtry a customizace

UI musí mít FILTRY (jinak je 50 tokenů moc):

```
[ ] Show only score > 60
[ ] Smart money cluster only
[ ] Hot narrative only
[ ] Dev verified only
[ ] Hide rejected
[ ] Manual approval mode (no auto-buy)
```

**Manual approval mode** — kritické pro paper trading:
- Bot navrhne BUY
- Ty potvrdíš (klik) nebo zamítneš
- Po týdnu pozorování se rozhodneš jestli auto-mode

---

## Mobilní view (později)

Mobilní app pro ALERTY:
- Push notification při STRONG_BUY
- Quick approve/reject
- Active positions s P&L
- Žádný plný pipeline view (na mobilu nemá smysl)

---

## Metafora pro pochopení

```
Sledovat tohle UI je jako sledovat živou kuchyň v restauraci:

🔥 Šéfkuchař (Stage 0): "Nová objednávka!"
🛡️  Předkuchař (Stage 1): "Tohle smrdí" → pryč
🔬 Analytik (Stage 2-6): "Tohle vypadá zajímavě, sleduju..."
💰 Pokladník (Stage 7): "BUY!"
📊 Servírka (Active Pos): "Stůl 3 chce dezert (TP1 hit)"

Po pár dnech budeš vidět PATTERNS:
- Kdy je nejlepší čas tradovat
- Jaký score threshold reálně funguje
- Které sources jsou nejprediktivnější
- Kdy se nahromadí scammers (typicky 22-02 UTC)
```

---

## Roadmap pro UI implementaci

| Týden | Co | Status |
|-------|-----|--------|
| 1 | Backend kostra (Python + FastAPI) | TODO |
| 2 | Token state machine + WebSocket emit | TODO |
| 3 | React frontend MVP (Stage 0-1) | TODO |
| 4 | Pipeline stages 2-6 + score evolution | TODO |
| 5 | Token detail view + position monitoring | TODO |
| 6 | Performance tab + filtry | TODO |
| 7 | Animace + polishing | TODO |
| 8 | Paper trading mode | TODO |
| 9+ | Live trading (až paper prokáže value) | TODO |

---

## Související

- [../01-DETEKCE/99-scoring-algoritmus.md](../01-DETEKCE/99-scoring-algoritmus.md) — backend logika která feeduje UI
- [../01-DETEKCE/README.md](../01-DETEKCE/README.md) — 6 vrstev detekce co se zobrazují
- *(later)* `02-MCP-architecture.md` — jak opt-solana MCP zapadne do architektury
