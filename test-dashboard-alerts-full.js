const { chromium } = require('playwright');

(async () => {
  const browser = await chromium.launch({ headless: false });
  const page = await browser.newPage();

  console.log('=== TEST KOMPLETNÍHO FLOW ALERTŮ ===\n');
  await page.goto('http://localhost:5083');
  await page.waitForLoadState('networkidle');

  // Stav 1: Začátek - 3 nepřečtené alerty
  console.log('=== STAV 1: Začátek (3 nepřečtené) ===');
  let alertsVisible = await page.locator('#alerts-strip').isVisible();
  console.log('Alerts strip viditelný:', alertsVisible);

  if (!alertsVisible) {
    console.log('CHYBA: Alerts strip není viditelný na začátku!');
    await browser.close();
    return;
  }

  let countBadge = await page.locator('.badge.bg-warning-lt').first().textContent();
  console.log('Počet nepřečtených:', countBadge);
  await page.screenshot({ path: 'alerts-flow-step1.png', fullPage: true });

  // Stav 2: Klikni na "Přečíst" (1. alert)
  console.log('\n=== STAV 2: Kliknutí 1x na Přečíst ===');
  let readBtn = await page.locator('.btn-outline-warning').first();
  let readBtnVisible = await readBtn.isVisible().catch(() => false);

  if (!readBtnVisible) {
    console.log('CHYBA: Tlačítko Přečíst není viditelné!');
    await browser.close();
    return;
  }

  await readBtn.click();
  await page.waitForTimeout(2000);
  await page.waitForLoadState('networkidle');

  alertsVisible = await page.locator('#alerts-strip').isVisible().catch(() => false);
  console.log('Alerts strip viditelný:', alertsVisible);

  if (alertsVisible) {
    countBadge = await page.locator('.badge.bg-warning-lt').first().textContent();
    console.log('Počet nepřečtených:', countBadge);
  }
  await page.screenshot({ path: 'alerts-flow-step2.png', fullPage: true });

  // Stav 3: Klikni na "Přečíst" (2. alert)
  console.log('\n=== STAV 3: Kliknutí 2x na Přečíst ===');
  readBtn = await page.locator('.btn-outline-warning').first();
  readBtnVisible = await readBtn.isVisible().catch(() => false);

  if (readBtnVisible) {
    await readBtn.click();
    await page.waitForTimeout(2000);
    await page.waitForLoadState('networkidle');

    alertsVisible = await page.locator('#alerts-strip').isVisible().catch(() => false);
    console.log('Alerts strip viditelný:', alertsVisible);

    if (alertsVisible) {
      countBadge = await page.locator('.badge.bg-warning-lt').first().textContent();
      console.log('Počet nepřečtených:', countBadge);
    }
    await page.screenshot({ path: 'alerts-flow-step3.png', fullPage: true });
  } else {
    console.log('POZNÁMKA: Tlačítko Přečíst už není viditelné');
  }

  // Stav 4: Klikni na "Přečíst" (3. alert - poslední)
  console.log('\n=== STAV 4: Kliknutí 3x na Přečíst (poslední alert) ===');
  readBtn = await page.locator('.btn-outline-warning').first();
  readBtnVisible = await readBtn.isVisible().catch(() => false);

  if (readBtnVisible) {
    await readBtn.click();
    await page.waitForTimeout(2000);
    await page.waitForLoadState('networkidle');

    alertsVisible = await page.locator('#alerts-strip').isVisible().catch(() => false);
    console.log('Alerts strip viditelný:', alertsVisible);

    if (alertsVisible) {
      countBadge = await page.locator('.badge.bg-warning-lt').first().textContent().catch(() => '(nenalezen)');
      console.log('Počet nepřečtených:', countBadge);
    } else {
      console.log('✓ ÚSPĚCH: Alerts strip zmizel (všechny alerty přečteny)!');
    }

    await page.screenshot({ path: 'alerts-flow-step4-final.png', fullPage: true });
  } else {
    console.log('POZNÁMKA: Tlačítko Přečíst už není viditelné');
  }

  // Finální ověření
  console.log('\n=== FINÁLNÍ OVĚŘENÍ ===');
  const finalAlertsVisible = await page.locator('#alerts-strip').isVisible().catch(() => false);
  console.log('Alerts strip viditelný na konci:', finalAlertsVisible);

  const testPassed = !finalAlertsVisible;
  console.log('\n✓ TEST:', testPassed ? 'ÚSPĚCH - všechny alerty přečteny, strip zmizel ✓' : 'CHYBA - strip by měl zmizet ✗');

  await browser.close();
})();
