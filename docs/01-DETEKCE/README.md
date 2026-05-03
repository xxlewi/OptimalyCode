# 01-DETEKCE — Jak najít vítězné tokeny

> Jádro celé strategie. Když tohle umíš dobře, vyděláš. Když ne, prodáš.

---

## Klíčový insight: Twitter je POZDĚ

```
ČASOVÁ OSA jak se token šíří:

T+0s     Token vytvořen na Pump.fun
T+5s     ON-CHAIN signály se objeví        ← TADY je TVŮJ moment
T+30s    Smart money začíná kupovat        ← TADY ještě stíháš
T+2min   Bundleři dělají falešný objem
T+5min   Telegram alpha skupiny dostávají signály
T+15min  Influenceři posílají private message followerům
T+30min  První tweety od malých účtů
T+1h     Velké accounty na Twitteru          ← ZBYTEK světa = pozdě
T+2h     TikTok                              ← skoro každý už ví
T+4h     Cena na vrcholu, whales prodávají
T+24h    Cena -90%, většina retailu prodělává
```

**Náš edge: jednat v T+5s až T+2min na základě ON-CHAIN signálů.**

---

## 6 vrstev detekce

Každá vrstva má vlastní soubor s detaily, thresholdy, kódem.

| # | Vrstva | Typ | Váha | Soubor |
|---|--------|-----|------|--------|
| 1 | **Bezpečnost** | Filtr (pass/fail) | Disqualifier | [01-bezpecnost.md](./01-bezpecnost.md) |
| 2 | **Dev wallet** | #1 prediktor | 25 bodů | [02-dev-wallet.md](./02-dev-wallet.md) |
| 3 | **Holder distribuce** | #2 prediktor | 25 bodů | [03-holder-distribuce.md](./03-holder-distribuce.md) |
| 4 | **Liquidity velocity** | Akademicky #1 | 20 bodů | [04-liquidity-velocity.md](./04-liquidity-velocity.md) |
| 5 | **Smart money** | Potvrzovací | 20 bodů | [05-smart-money.md](./05-smart-money.md) |
| 6 | **Social signály** | Pozdní validátor | 10 bodů | [06-social-signaly.md](./06-social-signaly.md) |
| + | **Narrative rotace** | META vrstva | násobitel | [07-narrative-rotace.md](./07-narrative-rotace.md) |

**Celkem: 100 bodů + narrative multiplier**

---

## Jak vrstvy fungují dohromady

```
NOVÝ TOKEN
    │
    ▼
┌───────────────────────┐
│ V1: BEZPEČNOST        │  ← FILTR — když selže, KONEC
│ (binary: pass/fail)   │     vyřadí 70-80% tokenů
└──────┬────────────────┘
       │ pass
       ▼
┌───────────────────────┐
│ V2: DEV WALLET        │  → 0-25 bodů
│ (serial rugger? hist?)│     serial rugger = auto-fail
└──────┬────────────────┘
       │
       ▼
┌───────────────────────┐
│ V3: HOLDER DISTRIBUCE │  → 0-25 bodů
│ (sybil? cluster?)     │
└──────┬────────────────┘
       │
       ▼
┌───────────────────────┐
│ V4: LIQUIDITY VELOCITY│  → 0-20 bodů
│ (rychlost akumulace)  │
└──────┬────────────────┘
       │
       ▼
┌───────────────────────┐
│ V5: SMART MONEY       │  → 0-20 bodů
│ (cluster signal?)     │
└──────┬────────────────┘
       │
       ▼
┌───────────────────────┐
│ V6: SOCIAL VELOCITY   │  → 0-10 bodů (BONUS)
│ (ticker mentions)     │
└──────┬────────────────┘
       │
       ▼
┌───────────────────────┐
│ NARRATIVE MULTIPLIER  │  × 0.7 - 1.5
│ (hot trend?)          │
└──────┬────────────────┘
       │
       ▼
   FINÁLNÍ SKÓRE: 0-100+

   ≥ 80    STRONG BUY (rare)
   65-80   BUY
   50-65   WATCH (sleduj, nekupuj)
   < 50    SKIP
```

---

## Kde se to celé spojí

[**99-scoring-algoritmus.md**](./99-scoring-algoritmus.md) — kompletní implementace:
- Pseudokód scoring funkce
- Praktický workflow (co se děje každou sekundu)
- Konkrétní příklad na reálném tokenu
- Threshold tuning podle market regime

---

## Pořadí čtení

```
1. Tento README (jsi tady)
2. 01-bezpecnost.md         ← začni tady, nejjednodušší
3. 02-dev-wallet.md         ← #1 prediktor
4. 03-holder-distribuce.md  ← #2 prediktor
5. 04-liquidity-velocity.md ← akademický #1
6. 05-smart-money.md        ← potvrzovací
7. 06-social-signaly.md     ← jak NE-použít Twitter
8. 07-narrative-rotace.md   ← meta-pohled
9. 99-scoring-algoritmus.md ← kompletní obrázek
```
