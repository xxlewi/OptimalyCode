const { chromium } = require('playwright');

(async () => {
  const browser = await chromium.launch({ headless: false });
  const page = await browser.newPage();

  console.log('=== INTERAKČNÍ TEST: Označení alertu jako přečtený ===');
  await page.goto('http://localhost:5083');
  await page.waitForLoadState('networkidle');

  // Počáteční stav
  const alertsBefore = await page.locator('#alerts-strip');
  const alertsVisibleBefore = await alertsBefore.isVisible().catch(() => false);
  console.log('1. Alerts strip viditelný na začátku:', alertsVisibleBefore);

  if (alertsVisibleBefore) {
    const countBadge = await page.locator('.badge.bg-warning-lt').first();
    const countText = await countBadge.textContent();
    console.log('2. Počet nepřečtených alertů:', countText);

    // Najdi všechna tlačítka "Přečíst"
    const readButtons = await page.locator('button:has-text("Přečíst")').all();
    console.log('3. Počet tlačítek Přečíst:', readButtons.length);

    // Pokus se najít jakékoliv tlačítko
    const allButtons = await page.locator('button').all();
    console.log('4. Celkový počet tlačítek na stránce:', allButtons.length);

    // Detailní debug - podívej se na HTML alertů
    const alertsHTML = await alertsBefore.innerHTML();
    console.log('5. HTML alertů (prvních 500 znaků):', alertsHTML.substring(0, 500));

    // Zkus najít tlačítko jinak
    const readBtn = await page.locator('.btn-outline-warning').first();
    const readBtnVisible = await readBtn.isVisible().catch(() => false);
    console.log('6. Tlačítko s .btn-outline-warning viditelné:', readBtnVisible);

    if (readBtnVisible) {
      console.log('7. Klikám na tlačítko Přečíst...');
      await readBtn.click();

      // Počkat na AJAX odpověď (DotVVM postback)
      await page.waitForTimeout(2000);

      console.log('8. Čekám na update DOM...');
      await page.waitForLoadState('networkidle');

      // Screenshot po kliknutí
      await page.screenshot({ path: 'interaction-after-read.png', fullPage: true });
      console.log('9. Screenshot: interaction-after-read.png');

      // Ověř nový stav
      const alertsAfter = await page.locator('#alerts-strip');
      const alertsVisibleAfter = await alertsAfter.isVisible().catch(() => false);
      console.log('10. Alerts strip viditelný po kliknutí:', alertsVisibleAfter);

      if (alertsVisibleAfter) {
        const countBadgeAfter = await page.locator('.badge.bg-warning-lt').first();
        const countTextAfter = await countBadgeAfter.textContent();
        console.log('11. Počet nepřečtených alertů po kliknutí:', countTextAfter);
      } else {
        console.log('11. ✓ ÚSPĚCH: Alerts strip zmizel (všechny alerty přečteny)');
      }
    } else {
      console.log('7. PROBLÉM: Tlačítko Přečíst není viditelné');
      // Screenshot pro debug
      await alertsBefore.screenshot({ path: 'interaction-debug-alerts.png' });
      console.log('   Debug screenshot: interaction-debug-alerts.png');
    }
  } else {
    console.log('CHYBA: Alerts strip není viditelný na začátku testu');
  }

  console.log('\n=== TEST KLIKNUTÍ NA TICKER (InstrumentDetail navigace) ===');
  await page.goto('http://localhost:5083');
  await page.waitForLoadState('networkidle');

  const firstTicker = await page.locator('.signal-ticker-link').first();
  const tickerVisible = await firstTicker.isVisible().catch(() => false);
  console.log('12. První ticker viditelný:', tickerVisible);

  if (tickerVisible) {
    const tickerText = await firstTicker.textContent();
    console.log('13. Ticker text:', tickerText?.trim());

    const urlBefore = page.url();
    console.log('14. URL před kliknutím:', urlBefore);

    await firstTicker.click();
    await page.waitForTimeout(1000);

    const urlAfter = page.url();
    console.log('15. URL po kliknutí:', urlAfter);

    if (urlAfter.includes('InstrumentDetail')) {
      console.log('16. ✓ ÚSPĚCH: Navigace na InstrumentDetail funguje');
      await page.screenshot({ path: 'interaction-instrument-detail.png', fullPage: true });
      console.log('17. Screenshot: interaction-instrument-detail.png');
    } else {
      console.log('16. CHYBA: Navigace nefungovala');
    }
  }

  console.log('\n=== TEST DOKONČEN ===');
  await browser.close();
})();
