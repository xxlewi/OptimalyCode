# OptimalyTrading

Solana memecoin sniping pipeline s vícevrstvou detekcí. Pump.fun firehose → V1 Bezpečnost → V2 Dev Wallet score → (V3-V6 později) → V7 Buy decision.

## Stack

- **.NET 10** + Blazor Server (Interactive)
- **TimescaleDB pg17** (Postgres + time-series extension) — hypertabulky pro event stream
- **Redis 7** (volitelně, persistent cache)
- **Solnet** 8.7.0 (Solana RPC)
- **Marfusios.WebsocketClient** (PumpPortal stream)
- **EF Core 10.0.5**

## Quick start

### 1) Docker služby (Postgres + Redis + pgAdmin)

```bash
docker compose up -d
```

| Služba | Port | Login |
|---|---|---|
| TimescaleDB | localhost:**5436** | optimalytrading / optimalytrading_dev |
| pgAdmin | http://localhost:**8088** | admin@optimalytrading.local / admin |
| Redis | localhost:**6380** | (no auth) |

### 2) appsettings.Development.json

```bash
cp src/OptimalyTrading.Web/appsettings.Development.example.json \
   src/OptimalyTrading.Web/appsettings.Development.json
```

### Solana RPC volba

| Provider | URL | Cena | Limit | Použití |
|---|---|---|---|---|
| **Public mainnet** ⚠️ | `https://api.mainnet-beta.solana.com` | $0 | **BLOKUJE getTokenLargestAccounts (429)** | NEpoužívat pro V3 |
| **QuickNode docs-demo** | `https://docs-demo.solana-mainnet.quiknode.pro/` | $0 | 50 r/s, no SLA | Testing/development |
| **Helius free tier** | `https://mainnet.helius-rpc.com/?api-key=...` | $0 | 1M req/měsíc, 200 r/s | Lokální dev (signup, no card) |
| **Helius Developer** | (jako výše) | $49/mo | unlimited credits | **Production trading** |
| **QuickNode Build** | (vlastní URL) | $49/mo | 25M credits | Alternative |

Doporučená cesta: signup na [helius.dev](https://www.helius.dev/) (zdarma, no card) → vložit URL do `appsettings.Development.json`.

### 3) Migrace

```bash
dotnet ef database update --project src/OptimalyTrading.Infrastructure \
                          --startup-project src/OptimalyTrading.Web \
                          --context TradingDbContext
```

### 4) Spustit

```bash
dotnet run --project src/OptimalyTrading.Web
```

Otevři http://localhost:5083/debug — vidíš live PumpPortal stream + V1/V2 výsledky.

### 5) Tests

```bash
dotnet test
# 31+ tests, vše musí PASS
```

## Architektura

```
Domain ← Application ← Infrastructure ← Web
```

- **Domain** — entity (PumpPortalCreateEventEntity, V1SecurityCheckEntity, V2DevWalletCheckEntity), enums (V1FailReason, V2FailReason)
- **Application** — interfaces (`IV1SecurityCheckService`, `ISolanaTokenQuery`, `ISolanaWalletQuery`, `IDevWalletCache`...) + DTOs
- **Infrastructure** — EF Core, Solnet adaptery, V1/V2 services + workery, Redis cache
- **Web** — Blazor Server stránky, /health endpoint

## Detekční pipeline

```
PumpPortal WebSocket (subscribeNewToken)
  ↓
PumpPortalClient (persist do DB + LRU dedup)
  ↓
V1SecurityCheckQueue → V1SecurityCheckWorker (4 paraleln)
  ↓ (PASS only)
V2DevWalletQueue → V2DevWalletWorker (4 paralel)
  ↓ (Phase 3+ TBD)
V3 Holders → V4 Velocity → V5 Smart Money → V6 Social → V7 Buy
```

## Feature flags (`appsettings.json` → `Solana:`)

```json
{
  "Solana": {
    "RpcUrl": null,                          // null = public mainnet, jinak Helius URL
    "V1Enabled": true,
    "V2Enabled": true,
    "UseRedisCache": false,                  // true = Redis, false = in-memory cache
    "RedisConnectionString": "localhost:6380"
  }
}
```

## /health endpoint

```bash
curl http://localhost:5083/health
```

200 OK = vše zdravé. 503 = problém:
- PumpPortal disconnected > 60s
- DB nedostupná
- Queue overflow nebo pending > 80% kapacity

## Strom commit historie

| Phase | Commit | Co |
|---|---|---|
| 0 | dbd324b | PumpPortal Firehose + TimescaleDB persist |
| 0.5 | 4eb3b35 | Hypertable convert |
| 1 | f7b76be | V1 Bezpečnost (mint/freeze authority, bonding curve) |
| 1.5 | fad85b5 | 12 hardening fixů, Token-2022 layout |
| 1.6 | de77777 | T2022 offset bug fix + 9 fixů, integration tests |
| 2 | 9a9165e | V2 Dev Wallet score (lifetime, burst, age, SOL) |
| 2.5 | bee1f29 | V2 hardening — cache integrity + ISolanaWalletQuery adapter |
| 2.6 | a8928e8 | Score guards (balance/age) + V1 adapter + per-wallet locks |
| 2.7 | (this) | Production-ready: Redis, feature flags, integration tests, README |

## Known limitations

- **Public mainnet RPC** je rate-limited (~10-20 r/s). Pro produkci nutno Helius/QuickNode.
- **`getSignaturesForAddress` limit 1000** — pro 1500+ tx wallets je `walletAge` nepřesný (detekováno jako `WalletDataIncomplete` flag, age penalty se neaplikuje).
- **In-memory queue** — restart aplikace = posledních N tokenů co byly v queue, ale ne v DB jsou ztracené.
- **Žádný transactional persist + enqueue** — pokud DB persist proběhne ale enqueue do channelu selže (málo pravděpodobné při bounded channel s Wait mode), token V1 nečekanně přeskočí.

## Phase roadmap

- ✅ Phase 0: Firehose + persist
- ✅ Phase 1: V1 Bezpečnost
- ✅ Phase 2: V2 Dev Wallet score
- ⏳ Phase 3: V3 Holders score (largest accounts, distribution)
- ⏳ Phase 4: V4 Velocity (continuous aggregates nad subscribeTokenTrade)
- ⏳ Phase 5: V5 Smart Money (whale wallet tracking)
- ⏳ Phase 6: V6 Social (IPFS metadata + Twitter sentiment)
- ⏳ Phase 7: V7 Buy decision (paper trading)

Detailní docs viz `docs/`.
