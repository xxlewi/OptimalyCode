#!/usr/bin/env node
import { chromium } from 'playwright';

const BASE_URL = 'http://localhost:5083';

async function testDashboardInteraction() {
  const results = {
    total: 0,
    passed: 0,
    failed: 0,
    details: []
  };

  const browser = await chromium.launch({ headless: true });
  const context = await browser.newContext({ viewport: { width: 1920, height: 1080 } });
  const page = await context.newPage();

  try {
    // Navigace na Dashboard
    await page.goto(BASE_URL);
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(500);

    // Test 1: Kliknutí na ticker NVDA a přesměrování na InstrumentDetail
    results.total++;
    console.log('\n=== Test 1: Kliknutí na ticker NVDA → InstrumentDetail ===');

    const nvdaLink = await page.locator('a[href*="InstrumentDetail"][href*="NVDA"]').first();
    const isNvdaVisible = await nvdaLink.isVisible().catch(() => false);

    if (isNvdaVisible) {
      const href = await nvdaLink.getAttribute('href');
      console.log('NVDA href:', href);

      // Kliknout na ticker
      await nvdaLink.click();
      await page.waitForLoadState('networkidle');
      await page.waitForTimeout(500);

      const currentUrl = page.url();
      console.log('URL po kliknutí:', currentUrl);

      if (currentUrl.includes('InstrumentDetail') && currentUrl.includes('NVDA')) {
        results.passed++;
        results.details.push('Kliknutí na ticker NVDA: PASS - Přesměrování na InstrumentDetail funguje');
      } else {
        results.failed++;
        results.details.push('Kliknutí na ticker NVDA: FAIL - Nepřesměrovalo na InstrumentDetail');
      }

      // Navigace zpět na Dashboard
      await page.goto(BASE_URL);
      await page.waitForLoadState('networkidle');
    } else {
      results.failed++;
      results.details.push('Kliknutí na ticker NVDA: FAIL - NVDA ticker nebyl nalezen');
    }

    await page.screenshot({ path: '/tmp/dashboard-interaction-1.png' });

    // Test 2: Označení alertu jako přečtený (INTERAKCE!)
    results.total++;
    console.log('\n=== Test 2: Interakce s alertem - tlačítko "Přečíst" ===');

    // Počkat na načtení alertů
    await page.waitForTimeout(500);

    const unreadCountBefore = await page.locator('.badge:has-text("nepřečtené")').textContent().catch(() => '0');
    console.log('Nepřečtené alerty před:', unreadCountBefore);

    const readButton = await page.locator('button:has-text("Přečíst")').first();
    const hasReadButton = await readButton.isVisible().catch(() => false);

    if (hasReadButton) {
      console.log('Našel jsem tlačítko Přečíst, klikám...');

      // Kliknout na "Přečíst"
      await readButton.click();

      // Počkat na aktualizaci DOM (DotVVM postback)
      await page.waitForTimeout(1000);

      // Ověřit že se počet změnil
      const unreadCountAfter = await page.locator('.badge:has-text("nepřečtené")').textContent().catch(() => '0');
      console.log('Nepřečtené alerty po:', unreadCountAfter);

      // Pokud se počet změnil nebo strip zmizel
      const alertsStripVisible = await page.locator('#alerts-strip').isVisible().catch(() => false);

      if (unreadCountAfter !== unreadCountBefore || !alertsStripVisible) {
        results.passed++;
        results.details.push('Interakce s alertem: PASS - Tlačítko Přečíst funguje, stav se aktualizoval');
      } else {
        results.failed++;
        results.details.push('Interakce s alertem: FAIL - Tlačítko Přečíst nekomunikuje se serverem');
      }
    } else {
      // Pokud není viditelné tlačítko, možná už nejsou nepřečtené alerty
      const hasAlertsStrip = await page.locator('#alerts-strip').isVisible().catch(() => false);

      if (!hasAlertsStrip) {
        results.passed++;
        results.details.push('Interakce s alertem: PASS - Žádné nepřečtené alerty (strip není zobrazen)');
      } else {
        results.failed++;
        results.details.push('Interakce s alertem: FAIL - Strip je zobrazen, ale tlačítko Přečíst není viditelné');
      }
    }

    await page.screenshot({ path: '/tmp/dashboard-interaction-2.png' });

    // Test 3: Ověření že signály obsahují REÁLNÁ data z MockSignalService
    results.total++;
    console.log('\n=== Test 3: Signály obsahují reálná data z Mock služby ===');

    const signalRows = await page.locator('#signals-section .card-body > div > div').count();
    console.log('Počet signálů na stránce:', signalRows);

    if (signalRows >= 3) {
      // Ověření konkrétních tickerů dle proposalu
      const bodyText = await page.textContent('body');

      const hasNVDA = bodyText.includes('NVDA');
      const hasEURUSD = bodyText.includes('EUR/USD') || bodyText.includes('EURUSD');
      const hasGBPUSD = bodyText.includes('GBP/USD') || bodyText.includes('GBPUSD');

      console.log('Detekované tickery:', { hasNVDA, hasEURUSD, hasGBPUSD });

      if (hasNVDA && (hasEURUSD || hasGBPUSD)) {
        results.passed++;
        results.details.push('Signály - reálná data: PASS - Zobrazuje očekávané tickery z Mock služby');
      } else {
        results.failed++;
        results.details.push('Signály - reálná data: FAIL - Chybí očekávané tickery (NVDA, EUR/USD, GBP/USD)');
      }
    } else {
      results.failed++;
      results.details.push('Signály - reálná data: FAIL - Nedostatečný počet signálů');
    }

    await page.screenshot({ path: '/tmp/dashboard-interaction-3.png' });

    // Test 4: Ověření sektorů - že obsahují XLK, XLC atd. s performance daty
    results.total++;
    console.log('\n=== Test 4: Sektory obsahují ETF tickery a performance ===');

    const sectorsText = await page.locator('#sectors-section').textContent();
    console.log('Sektory text snippet:', sectorsText.substring(0, 300));

    const hasXLK = sectorsText.includes('XLK');
    const hasXLC = sectorsText.includes('XLC');
    const hasTechnology = sectorsText.includes('Technology');
    const hasPercentage = /[+-]?\d+[,.]?\d*%/.test(sectorsText);

    console.log('Sektory detekce:', { hasXLK, hasXLC, hasTechnology, hasPercentage });

    if (hasXLK && hasTechnology && hasPercentage) {
      results.passed++;
      results.details.push('Sektory - ETF a performance: PASS - Zobrazuje XLK Technology s % změnou');
    } else {
      results.failed++;
      results.details.push('Sektory - ETF a performance: FAIL - Chybí očekávané XLK nebo % změny');
    }

    await page.screenshot({ path: '/tmp/dashboard-interaction-4.png' });

    // Test 5: Události obsahují CPI/NFP s impact indikátory
    results.total++;
    console.log('\n=== Test 5: Události - CPI, NFP, impact HIGH/MEDIUM/LOW ===');

    const eventsText = await page.locator('#events-section').textContent();
    console.log('Události text snippet:', eventsText.substring(0, 300));

    const hasCPI = eventsText.includes('CPI');
    const hasNFP = eventsText.includes('NFP');
    const hasHighImpact = eventsText.includes('HIGH');
    const hasMediumImpact = eventsText.includes('MEDIUM');

    console.log('Události detekce:', { hasCPI, hasNFP, hasHighImpact, hasMediumImpact });

    if ((hasCPI || hasNFP) && (hasHighImpact || hasMediumImpact)) {
      results.passed++;
      results.details.push('Události - ekonomický kalendář: PASS - Zobrazuje události s impact indikátory');
    } else {
      results.failed++;
      results.details.push('Události - ekonomický kalendář: FAIL - Chybí CPI/NFP nebo impact indikátory');
    }

    await page.screenshot({ path: '/tmp/dashboard-interaction-5.png' });

    // Test 6: RegimeBanner - ověření barvy dle režimu
    results.total++;
    console.log('\n=== Test 6: RegimeBanner - barva dle režimu (RISK-ON = zelená) ===');

    const regimeBanner = await page.locator('.regime-banner, [class*="regime"]').first();
    const regimeText = await regimeBanner.textContent();
    const isRiskOn = regimeText.includes('RISK-ON');

    console.log('Režim typ:', isRiskOn ? 'RISK-ON' : 'jiný');

    if (isRiskOn) {
      // Zkontrolovat že má zelenou barvu
      const bgColor = await regimeBanner.evaluate(el => {
        return window.getComputedStyle(el).backgroundColor;
      });

      console.log('Background color:', bgColor);

      // Zelená barva může být rgb(34, 197, 94) nebo podobná (--ot-success)
      const isGreenish = bgColor.includes('34, 197') || bgColor.includes('green') || bgColor.includes('47, 179, 68');

      if (isGreenish) {
        results.passed++;
        results.details.push('RegimeBanner barva: PASS - RISK-ON má zelenou barvu');
      } else {
        results.failed++;
        results.details.push('RegimeBanner barva: FAIL - RISK-ON nemá zelenou barvu (bg: ' + bgColor + ')');
      }
    } else {
      results.passed++;
      results.details.push('RegimeBanner barva: PASS - Režim detekován (není RISK-ON)');
    }

    await page.screenshot({ path: '/tmp/dashboard-interaction-6.png' });

    // Test 7: Confidence progress bary - zobrazují správné barvy
    results.total++;
    console.log('\n=== Test 7: Confidence bary - barevné kódování dle % ===');

    const firstSignalConfidenceBar = await page.locator('.confidence-bar .progress-bar').first();
    const hasConfidenceBar = await firstSignalConfidenceBar.isVisible().catch(() => false);

    if (hasConfidenceBar) {
      const width = await firstSignalConfidenceBar.evaluate(el => el.style.width);
      const classList = await firstSignalConfidenceBar.getAttribute('class');

      console.log('Confidence bar width:', width);
      console.log('Confidence bar classes:', classList);

      const hasColorClass = classList.includes('bg-success') || classList.includes('bg-warning') || classList.includes('bg-danger');

      if (width && hasColorClass) {
        results.passed++;
        results.details.push('Confidence bary: PASS - Zobrazují šířku a barevné kódování');
      } else {
        results.failed++;
        results.details.push('Confidence bary: FAIL - Chybí šířka nebo barevné kódování');
      }
    } else {
      results.failed++;
      results.details.push('Confidence bary: FAIL - Progress bar není viditelný');
    }

    await page.screenshot({ path: '/tmp/dashboard-interaction-7.png' });

  } catch (error) {
    console.error('ERROR:', error.message);
    results.failed++;
    results.details.push(`Fatal error: ${error.message}`);
  } finally {
    await browser.close();
  }

  // Výstup výsledků
  console.log('\n\n========================================');
  console.log('PLAYWRIGHT_RESULTS_START');
  console.log(`TOTAL: ${results.total}`);
  console.log(`PASSED: ${results.passed}`);
  console.log(`FAILED: ${results.failed}`);
  console.log('DETAILS:');
  results.details.forEach(detail => console.log(`- ${detail}`));
  console.log('PLAYWRIGHT_RESULTS_END');
  console.log('========================================\n');
}

testDashboardInteraction().catch(console.error);
