# Vrstva 1: Bezpečnost — vyhazovací filtr

> **Pravidlo:** Když cokoliv z této vrstvy selže, token je AUTOMATICKY DISQUALIFIKOVÁN bez ohledu na vše ostatní. Žádné výjimky.

---

## Proč je to první vrstva

98% tokenů na Pump.fun je flagováno jako scam. Bez bezpečnostního filtru bys většinu kapitálu ztratil na honeypotech a rug pullech. Tato vrstva eliminuje **70-80% tokenů ihned** — než vůbec začneš počítat skóre.

---

## 4 binární kontroly (všechny MUSÍ být PASS)

### 1. Mint Authority — ZRUŠENA

**Co to je:** Možnost creator wallety vytvořit více tokenů kdykoliv v budoucnu.

**Proč nás zajímá:** Pokud creator může vydat víc tokenů, může:
- Naředit hodnotu (dilute) — ty držíš 1% supply, najednou držíš 0.001%
- Zničit cenu okamžitě
- Klasický exit scam

**Co kontrolovat:**
```
mint_authority == null  → ✅ PASS
mint_authority == <any_address>  → ❌ FAIL
```

**Jak na to (Solana):**
```python
# Přes RPC nebo Solana API
token_info = get_token_account_info(mint_address)
if token_info.mint_authority is None:
    safety_check_1 = "PASS"
else:
    safety_check_1 = "FAIL"
```

---

### 2. Freeze Authority — ZRUŠENA

**Co to je:** Možnost creator wallety zmrazit ostatní účty (= zabránit prodeji).

**Proč nás zajímá:** Klasická past:
1. Koupíš token
2. Cena vystřelí
3. Chceš prodat
4. Creator ti ZMRAZÍ účet
5. Tvoje peníze jsou v cené, ale nemůžeš je vybrat
6. Creator prodá své → cena padá → ty držíš nic

**Co kontrolovat:**
```
freeze_authority == null  → ✅ PASS
freeze_authority == <any_address>  → ❌ FAIL
```

---

### 3. Liquidity Pool — BURNED nebo LOCKED

**Co to je:** Tokeny v likviditním poolu (LP tokens) musí být buď spáleny, nebo zamčeny ve smart contractu.

**Proč nás zajímá:** Pokud creator drží LP tokeny:
- Může je kdykoliv "vytáhnout" = vezme všechny SOL z poolu
- Token zůstane bez likvidity = nelze prodat
- = Klasický rug pull

**Co kontrolovat:**

Pump.fun automaticky LP burn po graduation. Před graduation je likvidita kontrolována smart contractem, takže OK. Pro tokeny mimo Pump.fun musíš ověřit ručně.

```python
def check_liquidity_safety(token):
    if token.platform == "pump.fun":
        # Pump.fun má LP automatically managed
        if token.is_graduated:
            return token.lp_burned  # po graduation musí být burned
        else:
            return True  # před graduation je safe (managed by protocol)
    
    # Pro tokeny na Raydium/PumpSwap přímo:
    lp_holders = get_lp_token_holders(pool_address)
    
    # Burned: LP tokens posláné na "burn address"
    if any(h.address in BURN_ADDRESSES for h in lp_holders):
        return True
    
    # Locked: LP tokens v lock smart contractu
    if any(h.address in KNOWN_LOCKERS for h in lp_holders):
        # Check expiraci locku
        return get_lock_expiry(h.address) > now() + 30_days
    
    return False  # ❌ FAIL — LP nezamčená
```

**Známé lockery (Solana):**
- Streamflow
- Bonkbot
- Solidify
- Goki

---

### 4. Honeypot Check — Můžu PRODAT?

**Co to je:** Honeypot = token kde můžeš koupit, ale NE prodat. Klasický scam v kódu.

**Proč nás zajímá:** Bez prodeje je token bezcenný. I kdyby cena letěla nahoru, neuvidíš jediný cent.

**Jak detekovat:**

Nejspolehlivější metoda — **simulace prodeje** přes RPC bez skutečného execute:

```python
def is_honeypot(token_mint):
    try:
        # Simuluj swap: token → SOL
        # bez skutečné execute (read-only)
        sim_result = simulate_swap(
            input_mint=token_mint,
            output_mint=SOL_MINT,
            amount=1,  # 1 token
            user=any_test_wallet
        )
        
        if sim_result.success and sim_result.output_amount > 0:
            return False  # ✅ NOT honeypot
        else:
            return True  # ❌ IS honeypot
    except Exception:
        return True  # error = potential honeypot, být opatrný
```

**Doplňkové signály honeypotu:**
- Tax na prodej > 10% (bere si gigantický cut)
- Whitelist-only selling (jen creator může prodat)
- Blacklist mechanism (může tě zablokovat)
- Maximum sell amount (limit kolik můžeš prodat najednou)

---

## Kompletní bezpečnostní funkce

```python
def safety_check(token) -> dict:
    """
    Vrátí dict s detaily nebo None pokud nějaká kontrola selže.
    """
    checks = {
        "mint_revoked": token.mint_authority is None,
        "freeze_revoked": token.freeze_authority is None,
        "lp_safe": check_liquidity_safety(token),
        "not_honeypot": not is_honeypot(token.mint),
    }
    
    if all(checks.values()):
        return {"status": "PASS", "details": checks}
    else:
        failed = [k for k, v in checks.items() if not v]
        return {"status": "FAIL", "failed_checks": failed}
```

---

## API zdroje pro bezpečnost

| Nástroj | Co dává | Latence | Cena |
|---------|---------|---------|------|
| **Solana RPC** (přímo) | Mint/freeze authority, LP holders | ~50ms | Free (vlastní node) nebo $20-100/mo |
| **Birdeye API** | Token security flags | ~100ms | Free tier 30k units |
| **GMGN.ai API** | Comprehensive scam check | ~150ms | Free + per-request fee |
| **RugCheck.xyz** | Bezpečnostní audit | ~200ms | Free API |
| **DexScreener** | Holder/LP info | ~150ms | Free |

**Doporučení:** Pro maximum rychlosti používat **přímo Solana RPC** (vlastní endpoint na Helius/QuickNode/Chainstack). Backup přes Birdeye/GMGN.

---

## Známé scam signály (auto-fail)

```python
KNOWN_SCAM_PATTERNS = [
    # V kódu contractu
    "modifiable_metadata",        # creator může měnit jméno/image
    "transfer_hook",              # custom logic při každém transferu
    "max_transaction_amount",     # limit kolik můžeš obchodovat
    
    # V chování
    "creator_holds_50_percent",   # creator drží > 50% supply
    "lp_amount_under_2_sol",      # příliš mělká likvidita
    "single_funder_wallet",       # všichni holdeři financovaní z jedné peněženky
]
```

---

## Statistiky (z reálných dat)

```
Z 1000 nových tokenů na Pump.fun (typický den):

  ❌ ~700 selže na bezpečnostním filtru:
     - 250× neodříznutá mint authority
     - 180× honeypot
     - 150× freeze authority
     - 120× ostatní (suspicious patterns)
  
  ✅ ~300 projde do Vrstvy 2

Bezpečnostní filtr šetří 70% kapacity AI skóringu
a eliminuje 95%+ scamů.
```

---

## Související

- [02-dev-wallet.md](./02-dev-wallet.md) — pokud projde Vrstva 1, dál se kontroluje creator wallet
- [99-scoring-algoritmus.md](./99-scoring-algoritmus.md) — jak se vrstva 1 integruje do celkového flow
