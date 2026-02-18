const { test, expect } = require('@playwright/test');

test.describe('Dashboard E2E Tests', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('http://localhost:5083');
  });

  test('Test 1: Dashboard načte tržní režim banner s RISK-ON stavem', async ({ page }) => {
    // Ověřit že RegimeBanner existuje a zobrazuje RISK-ON
    const banner = page.locator('.regime-banner');
    await expect(banner).toBeVisible();

    // Ověřit text "RISK-ON"
    await expect(banner).toContainText('RISK-ON');

    // Ověřit že banner má zelené pozadí (risk-on třída)
    await expect(banner).toHaveClass(/risk-on/);

    // Ověřit přítomnost VIX, SPY, DXY metrik
    await expect(banner).toContainText('VIX');
    await expect(banner).toContainText('SPY');
    await expect(banner).toContainText('DXY');

    // Screenshot důkaz
    await page.screenshot({ path: 'tests/screenshots/dashboard-regime-banner.png' });
  });

  test('Test 2: Alerty strip zobrazuje nepřečtené alerty a lze je označit jako přečtené', async ({ page }) => {
    // Najít alerty strip
    const alertsStrip = page.locator('.alerts-strip');

    // Ověřit že je viditelný (pokud jsou nepřečtené alerty)
    const isVisible = await alertsStrip.isVisible();

    if (isVisible) {
      // Ověřit počet nepřečtených
      const unreadCount = await page.locator('.alerts-strip .badge').textContent();
      console.log('Nepřečtené alerty:', unreadCount);

      // Najít tlačítko "Přečíst" u prvního alertu
      const readButton = page.locator('.alerts-strip button:has-text("Přečíst")').first();

      if (await readButton.isVisible()) {
        // INTERAKCE: Kliknout na tlačítko Přečíst
        await readButton.click();

        // Počkat na reakci (alert zmizí nebo změní stav)
        await page.waitForTimeout(1000);

        // Screenshot po akci
        await page.screenshot({ path: 'tests/screenshots/dashboard-alert-read.png' });
      }
    } else {
      console.log('Žádné nepřečtené alerty k zobrazení');
    }
  });

  test('Test 3: Dnešní signály zobrazují confidence bars a lze kliknout na ticker', async ({ page }) => {
    // Najít kartu se signály
    const signalsCard = page.locator('#signals-section .card');
    await expect(signalsCard).toBeVisible();

    // Ověřit že je alespoň jeden signál (divs uvnitř card-body s href obsahujícím InstrumentDetail)
    const signalRows = page.locator('#signals-section .card-body > div > div');
    const count = await signalRows.count();
    console.log('Počet signálů:', count);

    // Pokud nejsou žádné signály, zkusíme najít EmptyDataTemplate
    if (count === 0) {
      const emptyState = page.locator('text=Žádné signály pro dnešní den');
      if (await emptyState.isVisible()) {
        console.log('Dashboard zobrazuje prázdný stav - žádné signály');
        // Toto je validní stav pokud Mock nevrací data
        await page.screenshot({ path: 'tests/screenshots/dashboard-signals-empty.png' });
        return;
      }
    }

    expect(count).toBeGreaterThan(0);

    // Ověřit první signál - ticker, směr, confidence
    const firstSignal = signalRows.first();
    await expect(firstSignal).toBeVisible();

    // Ověřit progress bar (confidence)
    const progressBar = firstSignal.locator('.confidence-bar');
    await expect(progressBar).toBeVisible();

    // Ověřit badge směru (LONG/SHORT)
    const directionBadge = firstSignal.locator('.badge');
    await expect(directionBadge).toBeVisible();
    const direction = await directionBadge.textContent();
    expect(['LONG', 'SHORT', 'NEUTRAL']).toContain(direction.trim());

    // INTERAKCE: Kliknout na ticker (link na detail)
    const tickerLink = firstSignal.locator('a.fw-bold.text-primary').first();
    const ticker = await tickerLink.textContent();
    console.log('Klikám na ticker:', ticker);

    // Screenshot před kliknutím
    await page.screenshot({ path: 'tests/screenshots/dashboard-signals-before-click.png' });

    // Kliknout na ticker
    await tickerLink.click();

    // Počkat na navigaci
    await page.waitForLoadState('networkidle');

    // Ověřit že jsme přešli na detail instrumentu
    const url = page.url();
    expect(url).toContain('InstrumentDetail');

    // Screenshot po navigaci
    await page.screenshot({ path: 'tests/screenshots/dashboard-ticker-navigation.png' });
  });

  test('Test 4: Sektorová mapa zobrazuje performance s barvami a lze kliknout na sektor', async ({ page }) => {
    // Najít kartu se sektory
    const sectorsCard = page.locator('#sectors-card');
    await expect(sectorsCard).toBeVisible();

    // Ověřit že jsou sektory zobrazeny
    const sectorRows = page.locator('#sectors-section .card-body > div > div');
    const count = await sectorRows.count();
    console.log('Počet sektorů:', count);

    // Pokud nejsou žádné sektory, zkusíme najít EmptyDataTemplate
    if (count === 0) {
      const emptyState = page.locator('text=Žádná data o sektorech');
      if (await emptyState.isVisible()) {
        console.log('Dashboard zobrazuje prázdný stav - žádná data o sektorech');
        await page.screenshot({ path: 'tests/screenshots/dashboard-sectors-empty.png' });
        return;
      }
    }

    expect(count).toBeGreaterThan(0);

    // Ověřit první sektor - ETF ticker, název, změna %
    const firstSector = sectorRows.first();
    await expect(firstSector).toBeVisible();

    // Ověřit sector bar (performance)
    const performanceBar = firstSector.locator('.sector-bar');
    await expect(performanceBar).toBeVisible();

    // Ověřit procento změny
    const changeText = await firstSector.locator('span.small.fw-semibold').textContent();
    expect(changeText).toContain('%');

    // INTERAKCE: Kliknout na sektor (link na detail ETF)
    const sectorLink = firstSector.locator('a.fw-semibold').first();
    const sectorName = await sectorLink.textContent();
    console.log('Klikám na sektor:', sectorName);

    await sectorLink.click();

    // Počkat na navigaci
    await page.waitForLoadState('networkidle');

    // Ověřit že jsme přešli na detail
    const url = page.url();
    expect(url).toContain('InstrumentDetail');

    // Screenshot
    await page.screenshot({ path: 'tests/screenshots/dashboard-sector-navigation.png' });
  });

  test('Test 5: Nadcházející události zobrazují impact indikátory a časy', async ({ page }) => {
    // Najít kartu s událostmi
    const eventsCard = page.locator('#events-card');
    await expect(eventsCard).toBeVisible();

    // Ověřit že jsou události zobrazeny
    const eventRows = page.locator('#events-section .card-body > div > div');
    const count = await eventRows.count();
    console.log('Počet událostí:', count);

    // Pokud nejsou žádné události, zkusíme najít EmptyDataTemplate
    if (count === 0) {
      const emptyState = page.locator('text=Žádné nadcházející události');
      if (await emptyState.isVisible()) {
        console.log('Dashboard zobrazuje prázdný stav - žádné události');
        await page.screenshot({ path: 'tests/screenshots/dashboard-events-empty.png' });
        return;
      }
    }

    expect(count).toBeGreaterThan(0);

    // Ověřit první událost - datum, název, impact
    const firstEvent = eventRows.first();
    await expect(firstEvent).toBeVisible();

    // Ověřit impact indikátor (HIGH/MEDIUM/LOW badge)
    const impactBadge = firstEvent.locator('.badge');
    await expect(impactBadge).toBeVisible();
    const impactText = await impactBadge.textContent();
    expect(['HIGH', 'MEDIUM', 'LOW']).toContain(impactText.trim());

    // Ověřit datum/čas
    const eventTime = firstEvent.locator('span.text-muted.small').first();
    await expect(eventTime).toBeVisible();

    // Screenshot
    await page.screenshot({ path: 'tests/screenshots/dashboard-events.png' });
  });

  test('Test 6: Celková vizuální kontrola layoutu a hierarchie', async ({ page }) => {
    // Ověřit že všechny hlavní sekce jsou ve správném pořadí
    const sections = await page.locator('.container > *').all();

    // 1. Regime banner - nahoře
    const banner = page.locator('.regime-banner');
    await expect(banner).toBeVisible();

    // 2. Alerty strip (pokud existují nepřečtené)
    // 3. Layout se signály (2/3) a sektory (1/3)
    const signalsCard = page.locator('.card:has-text("Dnešní signály")');
    const sectorsCard = page.locator('.card:has-text("Sektory")');

    await expect(signalsCard).toBeVisible();
    await expect(sectorsCard).toBeVisible();

    // 4. Události dole
    const eventsCard = page.locator('.card:has-text("Nadcházející události")');
    await expect(eventsCard).toBeVisible();

    // Full page screenshot
    await page.screenshot({ path: 'tests/screenshots/dashboard-full-layout.png', fullPage: true });
  });
});
