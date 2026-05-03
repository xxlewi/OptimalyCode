# Lekce 1: Zaklady agresivniho tradingu s AI

> Pro: Lewi (zkuseny dlouhodoby investor, novy v intraday a crypto)
> Datum: 2026-05-02

---

## Cast 1: Jak funguje obchodovani obecne (co uz vis, ale jinak)

Ty obchodujes akcie dlouhodobe. Kupis Apple za $150, za 2 roky je za $200, prodas. Jednoduche.

**Agresivni intraday trading je uplne jiny sport:**

- Obchod trva minuty az hodiny (ne mesice/roky)
- Nestaras se co firma dela, jestli ma dobry produkt
- Staras se POUZE o pohyb ceny v pristi hodine
- Cil: udelat hodne malych (nebo strednich) zisku za den

Jako bys misto investovani do nemovitosti delal flipy — koupis, rychle opravis, prodas. Rychle, casto, s riskem.

---

## Cast 2: Co je VOLATILITA a proc je to tvuj nejlepsi kamarad

Volatilita = jak moc cena skace nahoru a dolu.

```
NIZKA VOLATILITA (nudna akcie, treba Coca-Cola):

  $62.10 ___________/\___________/\___________
  $62.00 ____________________________________________
  $61.90 ___/\_______________________________________

  Za cely den se pohnula o $0.20. Nic se nedeje. Spi se u toho.


VYSOKA VOLATILITA (Bitcoin, memecoin, 0DTE opce):

  $70,000  _                    _
  $69,000   \    /\    /\      / \
  $68,000    \  /  \  /  \    /   \     /
  $67,000     \/    \/    \  /     \   /
  $66,000                  \/       \_/

  Za hodinu se pohnul o $4,000. TADY se delaji prachy.
```

**Proc volatilita = prachy?**

Protoze kupujes DOLE a prodavas NAHORE (nebo naopak pri "shortu"). Cim vetsi skoky, tim vic prilezitosti. Bez volatility neni co obchodovat.

---

## Cast 3: Long vs Short — muzes vydelat i kdyz cena PADA

Tohle je zakladni vec co v dlouhodobem investovani moc nepouzijes:

**LONG (sazis ze cena PUJDE NAHORU):**
```
Koupis Bitcoin za $67,000
Cena jde na $68,000
Prodas → zisk $1,000
```

**SHORT (sazis ze cena PUJDE DOLU):**
```
"Pujcis si" Bitcoin a hned ho prodas za $67,000
Cena spadne na $66,000
Koupis zpet za $66,000 a vratis → zisk $1,000
```

Short je jako kdyby sis pujcil kamaraduv iPhone, prodal ho za 30 000 Kc, pockal az vyjde novejsi model a stary zlevni na 20 000 Kc, koupil ho zpet a vratil kamaradovi. Rozdil 10 000 Kc je tvuj.

Na burze tohle dela broker automaticky. Ty jen kliknes "Short" misto "Buy".

**Proc je to dulezite:** V intraday obchodovani vydelavas jak pri rustu TAK pri poklesu. Dvojnasobek prilezitosti.

---

## Cast 4: Paka (Leverage) — zesilovac zisku I ztrat

Tohle je KLICOVY koncept pro agresivni trading.

**Bez paky:**
```
Mas $1,000 na uctu.
Koupis Bitcoin za $1,000.
Cena stoupne o 1% → zisk $10.
Meh.
```

**S 10x pakou:**
```
Mas $1,000 na uctu.
Burza ti "pujci" dalsich $9,000.
Koupis Bitcoin za $10,000.
Cena stoupne o 1% → zisk $100 (10% tveho uctu!)

ALE POZOR:
Cena KLESNE o 1% → ztrata $100 (10% tveho uctu!)
Cena klesne o 10% → ztrata $1,000 = CEL UCET = LIQUIDATION
```

**Liquidation** = burza ti automaticky zavre pozici protoze uz nemas cim platit ztrata. Paka 10x znamena ze 10% pokles = smazany ucet.

**Pravidlo:** Vyssi paka = vyssi zisk ALE taky rychlejsi smrt. Proto existuje stop-loss.

### Stop-loss a Take-profit

```
Koupis BTC za $67,000 s 10x pakou.

Stop-loss nastavis na $66,800 (-$200 = max co jsi ochoten ztratit)
Take-profit nastavis na $67,800 (+$800 = kde chces vybrat zisk)

Scenar A: Cena jde nahoru → automaticky prodano za $67,800 → ZISK $800
Scenar B: Cena jde dolu → automaticky prodano za $66,800 → ZTRATA $200

Pomer: Riskujes $200 abyses vyddelal $800 = pomer 1:4 (Risk:Reward)
```

**Proc je pomer 1:4 dulezity?**

Protoze i kdyz mas pravdu jen ve 30 % pripadu, porad vydelavas:

```
10 obchodu:
  7x prohra: 7 × (-$200) = -$1,400
  3x vyhra:  3 × (+$800) = +$2,400

ZISK: +$1,000 i pri 30% uspesnosti!
```

To je cela pointa asymetricke strategie — nemusis mit pravdu casto, staci aby vyhra byla MNOHEM vetsi nez prohra.

---

## Cast 5: Co je BREAKOUT — nase hlavni strategie

### Prazina metafora

Predstav si ze mackas pruzinu. Cim vic ji mackas, tim silneji vystrell.

Cena se chova stejne. Kdyz se cena dlouho pohybuje v uzkem pasmu (trh je nerozhodny), nastava KOMPRESE. A pak prijde moment kdy jedna strana (kupci nebo prodejci) prevazi a cena VYSTRELI.

```
FAZE 1 — Komprese (pruzina se macka):

  $100.50 |     /\
  $100.25 |   /    \    /\
  $100.00 | /       \ /    \  /\  /\  /\    ← cena se zuzi a zuzi
  $99.75  |                       \/  \/
  $99.50  |

FAZE 2 — Breakout (pruzina vystreli):

  $102.00 |                              /
  $101.50 |                            /
  $101.00 |                          /      ← BOOM! Cena vystreli
  $100.50 |     /\                 /
  $100.25 |   /    \    /\       /
  $100.00 | /       \ /    \  /\/
  $99.75  |
```

### Proc breakouty funguji?

1. **Komprese** = trh nevy jestli nahoru nebo dolu. Vsichni cekaji.
2. Prijde **spoustec** (velka objednavka, zprava, earnings report)
3. Jedna strana zacne agresivne kupovat/prodavat
4. Ostatni se PRIDAJI (FOMO — "nechci zmeskat pohyb!")
5. Cena AKCELERUJE jednim smerem

### Problem: Fakeout (falesny breakout)

```
PRAVY BREAKOUT:                    FALESNY BREAKOUT (fakeout):

  Cena prorazei a POKRACUJE:        Cena prorazi ale VRATI SE:

        /                                 /\
       /                                /    \
      /                                /      \
  ___/                             ___/        \___
  komprese                         komprese    ↑
                                          zpet v pasmu
```

**90 % breakoutu je falesnych.** Cena vyskoci, nalaka lidi aby koupili, a pak spadne zpet (nebo niz).

A PRESNE TADY nastupuje AI — naucit se ROZLISIT pravy breakout od falesneho.

---

## Cast 6: Jak AI rozlisuje pravy breakout od falesneho

AI (konkretne model XGBoost) se podiva na TISICE historickych breakoutu a nauci se vzory:

### Co ma PRAVY breakout spolecne:

| Signal | Co to znamena lidsky |
|--------|---------------------|
| VELKY OBJEM | Hodne lidi realne kupuje, ne jen par spekulantu |
| Order flow imbalance | V "knize objednavek" je 80% kupcu vs 20% prodejcu |
| Dlouha komprese pred tim | Pruzina se mackala dlouho → silnejsi vybuich |
| Vysoka rychlost pohybu | Cena se RYCHLE pohnula, ne pomalu |
| Pozitivni zpravy | News/Twitter jsou bullish → fundamentalni duvod |

### Co ma FALESNY breakout spolecne:

| Signal | Co to znamena lidsky |
|--------|---------------------|
| MALY OBJEM | Jen par lidi kupuje, snadno se to otoci |
| Vyrovnany order flow | 50/50 kupci vs prodejci — zadna jasna sila |
| Kratka komprese | Pruzina se skoro nemackala → slaby vystriel |
| Pomaly pohyb | Cena se loudala — zadna urgence |
| Zadne zpravy | Neni fundamentalni duvod proc by mela cena rust |

**AI NEDELA NIC MAGICKEHO** — jen se podiva na techto 5-10 cisel najednou a rekne:

```
"Tohle vypada jako pravy breakout, SKORE 87/100" → KUP
"Tohle vypada jako fake, SKORE 23/100" → NEDELEJ NIC
```

Clovek by musel ty cisla sledovat manualne a rozhodovat se za sekundy. AI to zvladne za milisekundy a bez emoci.

---

## Cast 7: MEMECOIN SNIPING — ta druha cesta

### Co je Pump.fun

Pump.fun je webova stranka na Solane kde KDOKOLIV muze vytvorit novy token za 2 minuty:

```
1. Otevres pump.fun
2. Napises jmeno: "SuperDogeCoin"
3. Nahraes obrazek psa
4. Kliknes "Create"
5. Token existuje. Kdokoliv ho muze koupit.
```

Kazdy den se takhle vytvori TISICE novych tokenu.

### Zivotni cyklus typickeho memecoinu

```
MINUTY 0-5: Token vytvoren
  Cena: $0.000001
  Kupuji: jen tvurce a jeho kamaradi

MINUTY 5-30: Zacina se sirit
  Cena: $0.00001 (10x)
  Nekdo to posti na Twitter, lidi to vidi

HODINA 1-4: Hype (pokud se chyti)
  Cena: $0.001 (1000x od zacatku!)
  Vsichni o tom mluvi, FOMO, lidi kupuji jako blazni

HODINA 4-24: Vrchol a pad
  Cena: $0.01 (peak) → $0.0001 (pad)
  Tvurce proda vsechno (= "rug pull"), cena spadne
  Ti co koupili na vrcholu, ztraci 99%
```

### Kde je prilezitost?

```
TY CHCES BYT TADY:
        |
        v
  $0.001|                    /\
        |                   /  \
        |                  /    \
  $0.0001                /      \________
  $0.00001|         ___/
  $0.000001|_______/
           0min  5min  30min  1h   4h   24h

  Koupit v minute 1-5, prodat v hodine 1-4.
  Zbytek te nezajima.
```

### Proc vetsina tokenu selze

- **Rug pull** — tvurce proda vsechno a zmizi (podvod)
- **Honeypot** — muzes koupit ale nemuzes prodat (podvod v kodu)
- **Zadny hype** — nikdo se o tom nedozvi, token umre
- **Konkurence** — vytvori se 100 podobnych tokenu, pozornost se rozredi

### Co dela sniper bot

```
KAZDOU SEKUNDU:

  1. Sleduje blockchain: "Novy token vytvoren!"

  2. AI OKAMZITE ZKONTROLUJE (< 1 sekunda):

     Bezpecnost kodu:
     [x] Muzu prodat zpet?           (neni honeypot?)
     [x] Tvurce nema "kill switch"?  (nemuze zmrazit ucty?)
     [x] Likvidita je zamcena?       (nemuze vybrat vsechny penize?)

     Kdo to vytvoril:
     [x] Tato penezhenka vytvorila v minulosti uspesne tokeny?
     [x] Neni to znamy scammer?

     Socialni signaly:
     [x] Mluvi se o tom na Twitteru?
     [x] Sdili to nekdo s velkym dosahem?
     [x] Nakupuji "velryby" (penezhenky s hodne penezi)?

  3. SKORE: 78/100 → KUP za $20

  4. AUTOMATICKE PRAVIDLA:
     - Cena 5x  → prodej 50% (= $50, uz jsi v zisku)
     - Cena 10x → prodej dalscih 25% (= $50)
     - Cena 50x → prodej zbytek (= $250)
     - Cena -50% → prodej vsechno (= $10 ztrata)
```

### Matematika memecoin sniping

```
Za tyden udelam 50 snipu po $20 = investice $1,000

Vysledky:
  40x token umre        → 40 × (-$20)  = -$800
  5x token udela 2-3x   → 5 × (+$30)   = +$150
  3x token udela 5-10x  → 3 × (+$140)  = +$420
  2x token udela 50x+   → 2 × (+$980)  = +$1,960

ZISK: +$1,730 za tyden (173% tydne!)

Bez AI (nahodny nakup):
  48x token umre        → 48 × (-$20) = -$960
  2x token udela 2-5x   → 2 × (+$60)  = +$120

ZTRATA: -$840
```

**ROZDIL JE AI.** Bez nej je to cisty gambl. S nim je to gambl s EDGE (statistickou vyhodou).

---

## Cast 8: Order book — "rentgen" do trhu

Tohle je KLICOVY koncept ktery oddiluje profesionaly od amateru.

### Co je order book (kniha objednavek)?

Kdyz chces koupit Bitcoin, neexistuje jeden "obchod". Existuje KNIHA kde lidi rikaji:

```
PRODEJCI (asks/nabidky):          KUPCI (bids/poptavky):
"Prodaam za $67,500" (2 BTC)      "Koupim za $67,100" (5 BTC)
"Prodaam za $67,400" (1 BTC)      "Koupim za $67,050" (3 BTC)
"Prodaam za $67,350" (4 BTC)      "Koupim za $67,000" (8 BTC)
"Prodaam za $67,300" (0.5 BTC)    "Koupim za $66,950" (2 BTC)

         Nejnizsi ask: $67,300
         Nejvyssi bid: $67,100
         SPREAD: $200 (rozdil)
```

Aktualni cena je MEZI bidy a asky. Kdyz nekdo klikne "Market Buy" (kup hned za jakoukoliv cenu), jeho objednavka "snedi" nejnizsi ask a cena se posune nahoru.

### Order Flow Imbalance — nejmocnejsi signal

```
NORMALNI STAV (50/50):
  Kupci: ████████████ 50%
  Prodejci: ████████████ 50%
  → Cena se moc nehybe, zadny signal

IMBALANCE (80/20):
  Kupci: ████████████████████ 80%
  Prodejci: ████ 20%
  → Obrovska kupni sila! Cena MUSI jit nahoru (kratkodobe)
  → TOTO JE SIGNAL PRO NAKUP
```

Proc je tohle tak silne? Protoze to neni ODHAD — to je REALITA. Vidis SKUTECNE penize ktere cekaji na provedeni. Je to jako bys vedel ze v aukci je 80 % lidi ochotnych platit vic.

---

## Cast 9: Timeframy — jaky "zoom" na graf pouzivas

Kdyz se divas na graf ceny, muzes ho videt v ruznem priblizeni:

```
M1  (1-minutove svicky)  = mikroskop, vidis kazdy tiknutii
M5  (5-minutove svicky)  = detailni pohled
M15 (15-minutove svicky) = hlavni pracovni uroven pro intraday
H1  (1-hodinove svicky)  = strategicky kontext
H4  (4-hodinove svicky)  = denni trend
D1  (denni svicky)       = to co pouzivas ted pri dlouhodobem investovani
W1  (tydenni svicky)     = velky obrazek
```

### Multi-timeframe pristup (jak to delaji profici)

```
D1 (denni):   "Bitcoin je v UPtrendu" (roste posledni 2 tydny)
                          |
                          v
H1 (hodinovy): "Prave ted je mala korekce dolu" (pullback)
                          |
                          v
M15 (15min):   "Vidim kompresi, ceka se na breakout nahoru"
                          |
                          v
M5 (5min):     "ORDER FLOW 75% kupci, volume roste → VSTUP!"
```

Kazdy timeframe ti rekne neco jineho:
- **Velky** (D1/H4) = kam jde hlavni trend (nasmer se s nim, ne proti nemu!)
- **Stredni** (H1/M15) = kde je setup (komprese, breakout zona)
- **Maly** (M5/M1) = presny cas vstupu

---

## Cast 10: Risk Management — proc 95 % lidi prodela

Tohle je NEJDULEZITEJSI cast. Vazsne. Dulezitejsi nez AI, nez strategie, nez cokoliv.

### Pravidlo #1: Nikdy neriskuj vic nez 2% uctu na jeden obchod

```
Ucet: $10,000
Max risk na obchod: $200 (2%)

Proc? Protoze i pri 10 prohracch za sebou (coz se STANE):
10 × $200 = $2,000 ztrata = 20% uctu

Porad mas $8,000 a muzes pokracovat.

Kdybys riskoval 10% ($1,000):
10 × $1,000 = $10,000 = KONEC. Game over.
```

### Pravidlo #2: Risk:Reward minimum 1:3

```
Nikdy nevstupuj do obchodu kde:
  Potencialni ztrata: $200
  Potencialni zisk: $150

  To je 1:0.75 — I kdybys mel pravdu v 60% pripadu, vydelas minimum.

Vzdy chces:
  Potencialni ztrata: $200
  Potencialni zisk: $600-$800+

  To je 1:3-4 — staci mit pravdu ve 30% pripadu.
```

### Pravidlo #3: Nikdy nepresouuj stop-loss dal od ceny

```
Typicka chyba:

1. Koupis BTC za $67,000, stop-loss na $66,800
2. Cena jde na $66,850 — bliizi se ke stop-lossu
3. Myslis si: "Ale ono se to otoci, posunu stop na $66,600"
4. Cena jde na $66,650 — zase blizko
5. Posuneees na $66,400
6. Cena spadne na $66,000
7. Ztrata $1,000 misto puvodnicih $200

Tohle je #1 zabijak uctu. NIKDY to nedelej.
```

### Pravidlo #4: Denni limit ztrat

```
Pravidlo: Kdyz dnes ztratim 5% uctu ($500), KONCIM na dnes.

Proc: Protoze po serii ztrat zacnes delat emocionalni rozhodnuti.
"Musim to dnes dohnat" → vetsi pozice → vetsi ztrata → spirala smrti

Bot tohle resi automaticky — nema emoce.
```

---

## Cast 11: Proc AI bot > clovek

| Vlastnost | Clovek | Bot |
|-----------|--------|-----|
| Rychlost rozhodnuti | 2-5 sekund | 5 milisekund |
| Emoce po 5 prohrach | Panika, pomsta trading | Zadne, pokracuje dal |
| Sledovani 24/7 | Nerealne (spi, ji, zije) | Bez problemu |
| Dodrzovani pravidel | "Jeste jednou posunu SL..." | Pravidla jsou zakon |
| Zpracovani dat | 1 graf, par cisel | 50 signalu najednou |
| Konzistence | Pondeli jiny nez patek | Vzdy stejny |

**Hlavni vyhoda neni ze bot je chytrejsi — je DISCIPLINOVANEJSI.** A v tradingu je disciplina dulezitejsi nez inteligence.

---

## Cast 12: Slovnicek pojmu

| Pojem | Vysvetleni |
|-------|-----------|
| **Intraday** | Obchod otevreny a zavreny ve stejny den |
| **Scalping** | Ultra-kratke obchody (sekundy az minuty) |
| **Swing trading** | Obchody na dny az tydny |
| **Long** | Sazka na rust ceny (koupim, cekam az stoupne, prodam) |
| **Short** | Sazka na pokles ceny (pujcim, prodam, koupim levneji) |
| **Leverage/paka** | "Pujcka" od burzy ktera nasobi zisk i ztratu |
| **Liquidation** | Nuceny prodej kdyz ztrata presahne tvuj vklad |
| **Stop-loss (SL)** | Automaticky prodej pri urcite ztrate |
| **Take-profit (TP)** | Automaticky prodej pri urcitem zisku |
| **R:R (Risk:Reward)** | Pomer riskujes:muzes-ziskat (chces min. 1:3) |
| **Win rate** | Procento uspesnych obchodu (30% muze stacit!) |
| **Expectancy** | Prumerny zisk/ztrata na obchod dlouhodobe |
| **Breakout** | Cena prorazi kompresni zonu a vystreli |
| **Fakeout** | Falesny breakout — cena se vrati zpet |
| **Volatilita** | Jak moc cena skace (vyssi = vic prilezitosti) |
| **Order book** | Kniha vsech cekajicich objednavek (bidy a asky) |
| **Order flow** | Tok skutecnych objednavek — kdo kupuje, kdo prodava |
| **Spread** | Rozdil mezi nejlepsi kupni a prodejni cenou |
| **Slippage** | Rozdil mezi cenou kterou chces a kterou dostanes |
| **Volume** | Objem obchodu (vice = silnejsi signal) |
| **ATR** | Average True Range — meri prumernou volatilitu |
| **Timeframe** | Casovy rozliseni grafu (M1, M5, M15, H1, D1...) |
| **Blockchain** | Decentralizovana "ucetni kniha" transakci |
| **Token** | Vlastni "mince" na blockchainu (muze vytvorit kdokoliv) |
| **Memecoin** | Token bez realneho produktu, hodnota jen z hype |
| **Pump.fun** | Stranka kde vytvoris novy Solana token za 2 minuty |
| **Sniper bot** | Bot co monitoruje nove tokeny a kupuje v prvnich sekundach |
| **Rug pull** | Podvod — tvurce proda vsechny tokeny a zmizi |
| **Honeypot** | Podvod v kodu — muzes koupit ale nemuzes prodat |
| **Whale** | "Velryba" — penezhenka s hodne penezi, ovlivnuje cenu |
| **FOMO** | Fear Of Missing Out — strach ze zmesis prilezitost |
| **GEX** | Gamma Exposure — meri jak opce ovlivnuji pohyb ceny |
| **0DTE** | Zero Days To Expiration — opce co dnes expiruje |
| **DCA** | Dollar Cost Averaging — pravidelne nakupy po castech |
| **Paper trading** | Obchodovani s falesnymai penezi (testovani strategie) |
| **Backtesting** | Testovani strategie na historickych datech |
| **Edge** | Statisticka vyhoda ktera ti dava kladnou expectancy |

---

## Cast 13: Co dal?

Tohle byla teorie. Dalsi kroky:

1. **Lekce 2: Prakticky — jak vypada breakout na realnem grafu**
   - Ukazky pravych a falesnych breakoutu
   - Jak cist order book
   - Jak vypada ATR komprese

2. **Lekce 3: AI model — jak se uci rozlisovat breakout vs fakeout**
   - Co je XGBoost a jak funguje (jednoduche)
   - Jake data mu davame
   - Jak ho trenujeme

3. **Lekce 4: Staviime sniper bota — krok po kroku**
   - Pripojeni na Solanu / Binance
   - Prvni automaticky obchod (paper trading)
   - Monitoring a alerty

---

*Tohle neni financni poradenstvi. Je to vzdelavaci material. Trading s pakou a memecoiny muze vest ke ztrate veskereho kapitalu. Nikdy neobchoduj s penezi ktere si nemuzes dovolit ztratit.*
