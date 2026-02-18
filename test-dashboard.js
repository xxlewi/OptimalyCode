const { chromium } = require('playwright');

(async () => {
  const browser = await chromium.launch({ headless: false });
  const page = await browser.newPage();

  console.log('=== TEST 1: Navigace na Dashboard ===');
  await page.goto('http://localhost:5083');
  await page.waitForLoadState('networkidle');

  // Screenshot celé stránky
  await page.screenshot({ path: 'dashboard-full.png', fullPage: true });
  console.log('Screenshot: dashboard-full.png');

  console.log('\n=== TEST 2: Ověření tržního režimu banneru ===');
  const regimeBanner = await page.locator('.regime-banner').first();
  const regimeVisible = await regimeBanner.isVisible().catch(() => false);
  console.log('Regime banner viditelný:', regimeVisible);

  if (regimeVisible) {
    const regimeText = await regimeBanner.textContent();
    console.log('Regime text:', regimeText?.substring(0, 100));
  }

  console.log('\n=== TEST 3: Ověření alertů ===');
  const alertsStrip = await page.locator('#alerts-strip').first();
  const alertsVisible = await alertsStrip.isVisible().catch(() => false);
  console.log('Alerts strip viditelný:', alertsVisible);

  if (alertsVisible) {
    const alertCount = await page.locator('.badge.bg-warning-lt').first().textContent();
    console.log('Alert count:', alertCount);

    // Screenshot alertů
    await alertsStrip.screenshot({ path: 'dashboard-alerts.png' });
    console.log('Screenshot: dashboard-alerts.png');

    // Test kliknutí na "Přečíst"
    const readButton = await page.locator('button:has-text("Přečíst")').first();
    const readButtonVisible = await readButton.isVisible().catch(() => false);
    console.log('Tlačítko Přečíst viditelné:', readButtonVisible);

    if (readButtonVisible) {
      await readButton.click();
      await page.waitForTimeout(1000);
      await page.screenshot({ path: 'dashboard-after-read.png', fullPage: true });
      console.log('Screenshot po kliknutí na Přečíst: dashboard-after-read.png');

      // Ověř že se alert označil jako přečtený
      const alertsAfter = await page.locator('#alerts-strip').first();
      const alertsVisibleAfter = await alertsAfter.isVisible().catch(() => false);
      console.log('Alerts strip viditelný po kliknutí:', alertsVisibleAfter);

      if (alertsVisibleAfter) {
        const alertCountAfter = await page.locator('.badge.bg-warning-lt').first().textContent();
        console.log('Alert count po kliknutí:', alertCountAfter);
      }
    }
  }

  console.log('\n=== TEST 4: Ověření signálů ===');
  const signalsSection = await page.locator('#signals-section').first();
  const signalsVisible = await signalsSection.isVisible().catch(() => false);
  console.log('Signals section viditelný:', signalsVisible);

  if (signalsVisible) {
    const signalCount = await page.locator('#signals-card-title').locator('..').locator('.badge').first().textContent();
    console.log('Počet signálů:', signalCount);

    const signals = await page.locator('.signal-row').all();
    console.log('Počet řádků signálů:', signals.length);

    // Screenshot signálů
    await signalsSection.screenshot({ path: 'dashboard-signals.png' });
    console.log('Screenshot: dashboard-signals.png');

    // Test kliknutí na ticker
    if (signals.length > 0) {
      const firstTicker = await page.locator('.signal-ticker-link').first();
      const tickerText = await firstTicker.textContent();
      console.log('První ticker:', tickerText?.trim());

      await firstTicker.click();
      await page.waitForTimeout(1000);
      const currentUrl = page.url();
      console.log('URL po kliknutí na ticker:', currentUrl);
      await page.screenshot({ path: 'dashboard-after-ticker-click.png', fullPage: true });
      console.log('Screenshot: dashboard-after-ticker-click.png');

      // Vrátit se zpět
      await page.goto('http://localhost:5083');
      await page.waitForLoadState('networkidle');
    }
  }

  console.log('\n=== TEST 5: Ověření sektorů ===');
  const sectorsSection = await page.locator('#sectors-section').first();
  const sectorsVisible = await sectorsSection.isVisible().catch(() => false);
  console.log('Sectors section viditelný:', sectorsVisible);

  if (sectorsVisible) {
    const sectorsCard = await page.locator('#sectors-card').first();
    await sectorsCard.screenshot({ path: 'dashboard-sectors.png' });
    console.log('Screenshot: dashboard-sectors.png');

    const sectorRows = await page.locator('#sectors-card').locator('.d-flex.align-items-center.px-3.py-2').all();
    console.log('Počet sektorů:', sectorRows.length);

    if (sectorRows.length > 0) {
      const firstSector = await page.locator('#sectors-card a.fw-semibold').first();
      const sectorText = await firstSector.textContent();
      console.log('První sektor:', sectorText?.trim());
    }
  }

  console.log('\n=== TEST 6: Ověření nadcházejících událostí ===');
  const eventsSection = await page.locator('#events-section').first();
  const eventsVisible = await eventsSection.isVisible().catch(() => false);
  console.log('Events section viditelný:', eventsVisible);

  if (eventsVisible) {
    const eventsCard = await page.locator('#events-card').first();
    await eventsCard.screenshot({ path: 'dashboard-events.png' });
    console.log('Screenshot: dashboard-events.png');

    const eventRows = await page.locator('#events-card').locator('.d-flex.align-items-center.px-3.py-2').all();
    console.log('Počet událostí:', eventRows.length);

    // Ověř high impact badge
    const highImpactBadge = await page.locator('.badge.ot-impact-high').first();
    const highImpactVisible = await highImpactBadge.isVisible().catch(() => false);
    console.log('High impact badge viditelný:', highImpactVisible);
  }

  console.log('\n=== TEST 7: Ověření CSS stylů ===');
  const cssVariables = await page.evaluate(() => {
    const styles = getComputedStyle(document.documentElement);
    return {
      primary: styles.getPropertyValue('--ot-primary'),
      success: styles.getPropertyValue('--ot-success'),
      danger: styles.getPropertyValue('--ot-danger'),
      warning: styles.getPropertyValue('--ot-warning')
    };
  });
  console.log('CSS proměnné:', cssVariables);

  console.log('\n=== VŠECHNY TESTY DOKONČENY ===');

  await browser.close();
})();
