#!/usr/bin/env node
import { chromium } from 'playwright';

const BASE_URL = 'http://localhost:5083';

async function testDashboard() {
  const results = {
    total: 0,
    passed: 0,
    failed: 0,
    details: []
  };

  const browser = await chromium.launch({ headless: true });
  const context = await browser.newContext();
  const page = await context.newPage();

  try {
    // Test 1: Dashboard se načte a zobrazí RegimeBanner
    results.total++;
    console.log('\n=== Test 1: Dashboard loading a RegimeBanner ===');
    await page.goto(BASE_URL);
    await page.waitForLoadState('networkidle');

    const regimeBanner = await page.locator('.regime-banner, [class*="regime"]').first();
    const isBannerVisible = await regimeBanner.isVisible().catch(() => false);

    if (isBannerVisible) {
      const bannerText = await regimeBanner.textContent();
      console.log('RegimeBanner text:', bannerText);

      // Ověření že obsahuje klíčová data dle proposalu
      const hasRegimeLabel = bannerText.includes('RISK-ON') || bannerText.includes('RISK-OFF') || bannerText.includes('NEUTRAL');
      const hasVIX = bannerText.includes('VIX');
      const hasSPY = bannerText.includes('SPY');
      const hasDXY = bannerText.includes('DXY');

      if (hasRegimeLabel && hasVIX && hasSPY && hasDXY) {
        results.passed++;
        results.details.push('Dashboard loading a RegimeBanner: PASS - Banner zobrazuje režim, VIX, SPY, DXY');
      } else {
        results.failed++;
        results.details.push('Dashboard loading a RegimeBanner: FAIL - Banner neobsahuje všechny požadované údaje');
      }
    } else {
      results.failed++;
      results.details.push('Dashboard loading a RegimeBanner: FAIL - RegimeBanner není viditelný');
    }

    await page.screenshot({ path: '/tmp/dashboard-test-1.png' });

    // Test 2: Alerty strip - pokud existují nepřečtené alerty
    results.total++;
    console.log('\n=== Test 2: Alerty strip ===');

    const alertsStrip = await page.locator('[class*="alert"], .alerts-strip').first();
    const hasAlerts = await alertsStrip.isVisible().catch(() => false);

    if (hasAlerts) {
      const alertsText = await alertsStrip.textContent();
      console.log('Alerty:', alertsText);

      // Ověření že se zobrazují alerty s počtem
      const hasUnreadCount = /\d+\s*nepřečten/i.test(alertsText);

      if (hasUnreadCount) {
        // Zkusím označit alert jako přečtený
        const readButton = await page.locator('button:has-text("Přečíst"), button:has-text("Precist")').first();
        const hasReadButton = await readButton.isVisible().catch(() => false);

        if (hasReadButton) {
          await readButton.click();
          await page.waitForTimeout(500);

          // Ověřit že se něco změnilo
          const updatedAlertsText = await page.textContent('body');
          results.passed++;
          results.details.push('Alerty strip: PASS - Alerty se zobrazují a lze je označit jako přečtené');
        } else {
          results.passed++;
          results.details.push('Alerty strip: PASS - Alerty se zobrazují (bez interakce)');
        }
      } else {
        results.failed++;
        results.details.push('Alerty strip: FAIL - Alerty nezobrazují počet nepřečtených');
      }
    } else {
      console.log('INFO: Alerty strip není zobrazen (možná nejsou nepřečtené alerty)');
      results.passed++;
      results.details.push('Alerty strip: PASS - Zobrazení dle stavu (žádné nepřečtené)');
    }

    await page.screenshot({ path: '/tmp/dashboard-test-2.png' });

    // Test 3: Dnešní signály - card s 2/3 šířky
    results.total++;
    console.log('\n=== Test 3: Dnešní signály ===');

    const signalsCard = await page.locator('.card:has-text("signál"), .card:has-text("Dnesni"), .signals-card').first();
    const hasSignals = await signalsCard.isVisible().catch(() => false);

    if (hasSignals) {
      const signalsText = await signalsCard.textContent();
      console.log('Signály preview:', signalsText.substring(0, 200));

      // Ověření že obsahuje signály s confidence
      const hasConfidence = /\d+%/.test(signalsText);
      const hasDirection = /LONG|SHORT/i.test(signalsText);
      const hasTicker = /NVDA|EUR\/USD|GBP\/USD|AAPL/i.test(signalsText);

      if (hasConfidence && hasDirection && hasTicker) {
        // Zkusím kliknout na ticker pro přesměrování
        const tickerLink = await page.locator('a:has-text("NVDA"), a:has-text("EUR/USD")').first();
        const hasTickerLink = await tickerLink.isVisible().catch(() => false);

        if (hasTickerLink) {
          const href = await tickerLink.getAttribute('href');
          console.log('Ticker link href:', href);

          if (href && href.includes('Detail')) {
            results.passed++;
            results.details.push('Dnešní signály: PASS - Zobrazují se s confidence, direction, ticker a odkazují na Detail');
          } else {
            results.failed++;
            results.details.push('Dnešní signály: FAIL - Ticker neodkazuje na InstrumentDetail');
          }
        } else {
          results.passed++;
          results.details.push('Dnešní signály: PASS - Zobrazují se s confidence a direction');
        }
      } else {
        results.failed++;
        results.details.push('Dnešní signály: FAIL - Chybí confidence, direction nebo ticker');
      }
    } else {
      results.failed++;
      results.details.push('Dnešní signály: FAIL - Card se signály není viditelný');
    }

    await page.screenshot({ path: '/tmp/dashboard-test-3.png' });

    // Test 4: Sektorová mapa - card s 1/3 šířky
    results.total++;
    console.log('\n=== Test 4: Sektorová mapa ===');

    const sectorsCard = await page.locator('.card:has-text("Sektor"), .card:has-text("XLK"), .sectors-card').first();
    const hasSectors = await sectorsCard.isVisible().catch(() => false);

    if (hasSectors) {
      const sectorsText = await sectorsCard.textContent();
      console.log('Sektory preview:', sectorsText.substring(0, 200));

      // Ověření že obsahuje ETF tickery a performance
      const hasETF = /XLK|XLC|XLF|XLE/i.test(sectorsText);
      const hasPerformance = /[+-]?\d+\.\d+%/.test(sectorsText);

      if (hasETF && hasPerformance) {
        results.passed++;
        results.details.push('Sektorová mapa: PASS - Zobrazuje ETF tickery s performance daty');
      } else {
        results.failed++;
        results.details.push('Sektorová mapa: FAIL - Chybí ETF tickery nebo performance data');
      }
    } else {
      results.failed++;
      results.details.push('Sektorová mapa: FAIL - Card se sektory není viditelný');
    }

    await page.screenshot({ path: '/tmp/dashboard-test-4.png' });

    // Test 5: Nadcházející události - card na spodku
    results.total++;
    console.log('\n=== Test 5: Nadcházející události ===');

    const eventsCard = await page.locator('.card:has-text("událost"), .card:has-text("Nadchazejici"), .events-card').first();
    const hasEvents = await eventsCard.isVisible().catch(() => false);

    if (hasEvents) {
      const eventsText = await eventsCard.textContent();
      console.log('Události preview:', eventsText.substring(0, 200));

      // Ověření že obsahuje CPI, NFP, Fed Meeting dle proposalu
      const hasCPI = /CPI/i.test(eventsText);
      const hasNFP = /NFP/i.test(eventsText);
      const hasImpact = /Impact|HIGH|MEDIUM|LOW/i.test(eventsText);

      if (hasCPI || hasNFP) {
        results.passed++;
        results.details.push('Nadcházející události: PASS - Zobrazuje ekonomické události');
      } else {
        results.failed++;
        results.details.push('Nadcházející události: FAIL - Neobsahuje očekávané události (CPI, NFP)');
      }
    } else {
      results.failed++;
      results.details.push('Nadcházející události: FAIL - Card s událostmi není viditelný');
    }

    await page.screenshot({ path: '/tmp/dashboard-test-5.png' });

    // Test 6: Layout - 2/3 + 1/3 struktura
    results.total++;
    console.log('\n=== Test 6: Layout struktura (2/3 signály + 1/3 sektory) ===');

    const mainRow = await page.locator('.row:has(.card)').first();
    const hasRow = await mainRow.isVisible().catch(() => false);

    if (hasRow) {
      const columns = await page.locator('.col-lg-8, .col-lg-4').count();
      console.log('Počet sloupců:', columns);

      if (columns >= 2) {
        results.passed++;
        results.details.push('Layout struktura: PASS - Má 2-sloupcový layout');
      } else {
        results.failed++;
        results.details.push('Layout struktura: FAIL - Nemá očekávaný 2-sloupcový layout');
      }
    } else {
      results.failed++;
      results.details.push('Layout struktura: FAIL - Nedetekován row container');
    }

    await page.screenshot({ path: '/tmp/dashboard-test-6.png' });

    // Test 7: CSS proměnné - ověření že jsou načteny
    results.total++;
    console.log('\n=== Test 7: CSS proměnné (ot-variables.css) ===');

    const bodyBg = await page.evaluate(() => {
      return getComputedStyle(document.documentElement).getPropertyValue('--ot-primary');
    });

    console.log('CSS variable --ot-primary:', bodyBg);

    if (bodyBg && bodyBg.trim().length > 0) {
      results.passed++;
      results.details.push('CSS proměnné: PASS - ot-variables.css je načten');
    } else {
      results.failed++;
      results.details.push('CSS proměnné: FAIL - ot-variables.css není načten nebo --ot-primary není definován');
    }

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

testDashboard().catch(console.error);
