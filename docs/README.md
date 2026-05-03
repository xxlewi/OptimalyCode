# OptimalyTrading — Dokumentace

> Knowledge base pro Solana memecoin trading s AI

---

## Struktura

### [00-LEKCE/](./00-LEKCE/) — Učební materiály
Základy pro pochopení tradingu, blockchainu, memecoinů.

- [01-zaklady-agresivniho-tradingu.md](./00-LEKCE/01-zaklady-agresivniho-tradingu.md) — volatilita, páka, breakout, risk management

### [01-DETEKCE/](./01-DETEKCE/) — Detekce tokenů (HLAVNÍ ČÁST)
Jak najít tokeny co půjdou nahoru — 6 vrstev signálů + scoring algoritmus.

- [README.md](./01-DETEKCE/README.md) — přehled všech vrstev
- [01-bezpecnost.md](./01-DETEKCE/01-bezpecnost.md) — bezpečnostní filtr (mint, freeze, LP, honeypot)
- [02-dev-wallet.md](./01-DETEKCE/02-dev-wallet.md) — analýza dev wallety (#1 prediktor)
- [03-holder-distribuce.md](./01-DETEKCE/03-holder-distribuce.md) — holdeři + sybil detection
- [04-liquidity-velocity.md](./01-DETEKCE/04-liquidity-velocity.md) — likvidita velocity (akademicky #1)
- [05-smart-money.md](./01-DETEKCE/05-smart-money.md) — smart money tracking + cluster signals
- [06-social-signaly.md](./01-DETEKCE/06-social-signaly.md) — ticker velocity (NE Twitter!)
- [07-narrative-rotace.md](./01-DETEKCE/07-narrative-rotace.md) — meta-detekce trendů
- [99-scoring-algoritmus.md](./01-DETEKCE/99-scoring-algoritmus.md) — finální scoring + workflow

### [02-NASTROJE/](./02-NASTROJE/) — API a nástroje
*Bude doplněno: PumpPortal, DexScreener, GMGN, Birdeye, Bitquery API.*

### [03-ARCHITEKTURA/](./03-ARCHITEKTURA/) — UI a architektura systému

- [01-UI-design.md](./03-ARCHITEKTURA/01-UI-design.md) — Pipeline Live Dashboard (4 views, animace propadávání, tech stack)
- *(později)* `02-MCP-architecture.md` — opt-solana MCP server architektura

---

## Filozofie projektu

```
HLAVNÍ:    Established memecoin trading (PEPE, BONK, WIF...)
           - Stabilnější, předvídatelnější
           - Breakout strategie + páka 5-10×
           - 10-30% měsíčně realisticky

VEDLEJŠÍ:  Pump.fun sniping (opt-solana MCP)
           - Lottery ticket model
           - Malý kapitál ($300), občasný moonshot
           - Stejný MCP server, jiná logika
```

## Pořadí studia

1. Přečti `00-LEKCE/01-zaklady-agresivniho-tradingu.md`
2. Pak `01-DETEKCE/README.md` — přehled
3. Pak postupně 01-07 vrstvy detekce
4. Nakonec `99-scoring-algoritmus.md` — jak to dát dohromady

---

*Last updated: 2026-05-03*
