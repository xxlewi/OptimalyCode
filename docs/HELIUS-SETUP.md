# Helius RPC setup

Public Solana mainnet RPC blokuje `getTokenLargestAccounts` (HTTP 429) a má agresivní rate limity i pro ostatní metody. Pro production-grade detection je potřeba Helius (nebo QuickNode/Chainstack).

## Proč Helius?

| Co | Public mainnet | QuickNode docs-demo | **Helius free** | Helius Developer |
|---|---|---|---|---|
| Cena | $0 | $0 (no SLA) | **$0 (signup, no card)** | $49/mo |
| Rate limit | ~10 r/s, 429 na metodu | 50 r/s | **200 r/s** | unlimited |
| getTokenLargestAccounts | ❌ blokované | ✅ | ✅ | ✅ |
| getMultipleAccounts batch | ✅ slow | ✅ | ✅ | ✅ |
| Měsíční credit | — | — | **1M** | unlimited |
| Production SLA | ne | ne | best-effort | 99.9% |
| Enhanced APIs (DAS, NFT) | ne | ne | omezené | full |

Pro **OptimalyTrading detection** stačí free tier (1M req/měsíc = ~33k/den, naše pipeline ~5-10k/den V3 calls).

## Setup (5 min)

### 1. Signup

1. Otevři https://www.helius.dev/
2. **Sign up** — Google/email, **no credit card**
3. Po loginu → **Dashboard → API Keys**
4. Default API key se vytvoří automaticky, copy z dashboard

### 2. Konfigurace v aplikaci

Edit `src/OptimalyTrading.Web/appsettings.Development.json`:

```json
{
  "Solana": {
    "RpcUrl": "https://mainnet.helius-rpc.com/?api-key=YOUR_KEY_HERE",
    "V1SettleDelaySeconds": 4,
    "V3SettleDelaySeconds": 3,
    "V1Enabled": true,
    "V2Enabled": true,
    "V3Enabled": true
  }
}
```

**Pozor:**
- Settle delay snížen z 8s/5s na 4s/3s — Helius má rychlejší propagaci než public RPC
- Soubor `appsettings.Development.json` je v `.gitignore`, API key NIKDY necommituj

### 3. Restart aplikace

```bash
# Build + restart
dotnet build && dotnet run --project src/OptimalyTrading.Web
```

### 4. Verify

```bash
curl http://localhost:5083/health | jq
```

Očekávaný stav:
```json
{
  "ok": true,
  "checks": {
    "pumpportal": { "healthy": true },
    "database": { "healthy": true },
    "v1_queue": { "healthy": true },
    "v2_queue": { "healthy": true },
    "v3_queue": { "healthy": true }
  }
}
```

V `/debug` page po 1 minutě uvidíš real V3 data (top10 / dev / bc % a score 0-10) místo `rpc-holders` flag.

## Monitoring usage

Helius dashboard ukazuje:
- Requests/day per metoda
- Error rate
- Avg latency

Pokud dosáhneš limit 1M/měsíc, dostaneš email — upgrade na Developer ($49/mo) je 1-click.

## Alternativy

| Provider | Free tier | URL format | Použití |
|---|---|---|---|
| **Helius** ⭐ | 1M req/mo | `https://mainnet.helius-rpc.com/?api-key=X` | **Doporučeno** |
| Chainstack | 3M req/mo | `https://solana-mainnet.core.chainstack.com/...` | Alternativa |
| QuickNode | 25M credits/mo (Build $49) | `https://YOUR-ENDPOINT.solana-mainnet.quiknode.pro/X/` | Pro vysoký objem |
| Ankr | 30M req/mo (Premium $99) | `https://rpc.ankr.com/solana/X` | Multi-chain |

## Production deployment

Pro production trading (Phase 7+):

1. **Upgrade na Helius Developer** ($49/mo) — guaranteed SLA
2. **Použít separátní endpoint pro WebSocket subscriptions** (Helius má `wss://mainnet.helius-rpc.com/?api-key=...`)
3. **Setup metrics export** (Prometheus / Grafana) — sleduj rate limit usage
4. **Backup endpoint** — fallback na druhý provider při outage
